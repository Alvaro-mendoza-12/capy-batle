'use strict'

const ALLOWED_ORIGINS = new Set(['REAL_HUMAN_SESSION', 'AUTOMATED_TEST_RUN', 'DETERMINISTIC_SIMULATION'])
const INSTALL_HASH_PATTERN = /^[a-f0-9]{16,64}$/i
const ALLOWED_EVENTS = new Set([
  'session_start', 'session_end', 'tutorial_progress',
  'stage_start', 'stage_end', 'match_completed',
  'hero_deployed', 'hero_upgraded', 'hero_evolved',
  'economy_snapshot', 'perf_snapshot',
  'product_view', 'virtual_purchase',
  'real_iap_initiated', 'real_iap_pending', 'real_iap_completed',
  'real_iap_canceled', 'real_iap_restored', 'real_iap_duplicate_blocked', 'real_iap_failed',
])

const PII_KEY_PATTERNS = [
  /email/i, /phone/i, /tel/i, /\bip\b/i, /ipaddress/i, /fullname/i, /realname/i,
  /address/i, /street/i, /password/i, /secret/i, /token/i, /creditcard/i, /dni/i, /ssn/i,
]

function sanitizePayloadObject(raw) {
  let stripped = 0
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) {
    return { clean: {}, stripped }
  }
  const clean = {}
  for (const [key, value] of Object.entries(raw)) {
    if (key === '__proto__' || key === 'constructor' || key === 'prototype') {
      stripped++
      continue
    }
    if (PII_KEY_PATTERNS.some(re => re.test(key))) {
      stripped++
      continue
    }
    if (typeof value === 'string') {
      if (value.includes('@') && /\S+@\S+\.\S+/.test(value)) {
        stripped++
        continue
      }
      clean[key.slice(0, 48)] = value.slice(0, 128)
    } else if (typeof value === 'number' && Number.isFinite(value)) {
      clean[key.slice(0, 48)] = value
    } else if (typeof value === 'boolean') {
      clean[key.slice(0, 48)] = value
    }
  }
  return { clean, stripped }
}

function createAnalyticsHandlers({ store }) {
  async function ingestEvents(req) {
    if (req.body?.consentGranted !== true) {
      return { status: 403, body: { error: 'ANALYTICS_CONSENT_REQUIRED' } }
    }
    const installHash = String(req.body?.installHash || '').trim().toLowerCase()
    if (!INSTALL_HASH_PATTERN.test(installHash)) {
      return { status: 400, body: { error: 'INVALID_INSTALL_HASH' } }
    }
    const dataOrigin = String(req.body?.dataOrigin || '').trim()
    if (!ALLOWED_ORIGINS.has(dataOrigin)) {
      return { status: 400, body: { error: 'INVALID_DATA_ORIGIN' } }
    }
    const events = req.body?.events
    if (!Array.isArray(events) || events.length === 0 || events.length > 50) {
      return { status: 400, body: { error: 'INVALID_EVENT_BATCH' } }
    }

    const sessionId = String(req.body?.sessionId || '').trim().slice(0, 64)
    const nowIso = new Date().toISOString()
    const defaultUtcDay = Math.floor(Date.now() / 86_400_000)
    const stmt = store.db.prepare(`
      INSERT INTO capy_battle_analytics_events
        (install_hash, data_origin, event_name, event_utc_day, session_id, payload_json, received_at)
      VALUES (?, ?, ?, ?, ?, ?, ?)
    `)

    let acceptedCount = 0
    let strippedPiiFields = 0
    for (const item of events) {
      if (!item || typeof item !== 'object') continue
      const name = String(item.eventName || '').trim()
      if (!ALLOWED_EVENTS.has(name)) continue
      const utcDay = Number.isFinite(Number(item.utcDay)) && Number(item.utcDay) > 19000
        ? Math.trunc(Number(item.utcDay))
        : defaultUtcDay
      let parsedPayload = item.payload
      if (typeof parsedPayload === 'string') {
        try { parsedPayload = JSON.parse(parsedPayload) } catch { parsedPayload = {} }
      }
      const { clean, stripped } = sanitizePayloadObject(parsedPayload)
      strippedPiiFields += stripped
      stmt.run(installHash, dataOrigin, name, utcDay, sessionId, JSON.stringify(clean), nowIso)
      acceptedCount++
    }

    return {
      status: 200,
      body: {
        ok: true,
        acceptedCount,
        strippedPiiFields,
        dataOrigin,
        serverUnixUtc: Math.floor(Date.now() / 1000),
      },
    }
  }

  async function getSummary(req) {
    const requestedOrigin = String(req.query?.origin || 'REAL_HUMAN_SESSION').trim()
    if (!ALLOWED_ORIGINS.has(requestedOrigin)) {
      return { status: 400, body: { error: 'INVALID_DATA_ORIGIN' } }
    }

    const rows = store.db.prepare(`
      SELECT install_hash, event_name, event_utc_day, payload_json
      FROM capy_battle_analytics_events
      WHERE data_origin = ?
    `).all(requestedOrigin)

    const installs = new Map() // installHash -> { firstDay, days: Set }
    const tutorialStarted = new Set()
    const tutorialCompleted = new Set()
    const stages = new Map() // stage -> { started, completed, failed, abandoned }
    const heroPicks = new Map()
    const productViews = new Map()
    let matchDurationSum = 0
    let matchDurationCount = 0
    let iapCompleted = 0
    let perfFpsSum = 0, perfP95Sum = 0, perfTempSum = 0, perfCount = 0, perfCrashes = 0
    let upgradesCount = 0, evolutionsCount = 0

    for (const r of rows) {
      let info = installs.get(r.install_hash)
      if (!info) {
        info = { firstDay: r.event_utc_day, days: new Set() }
        installs.set(r.install_hash, info)
      }
      if (r.event_utc_day < info.firstDay) info.firstDay = r.event_utc_day
      info.days.add(r.event_utc_day)

      let p = {}
      try { p = JSON.parse(r.payload_json || '{}') } catch {}

      if (r.event_name === 'tutorial_progress') {
        tutorialStarted.add(r.install_hash)
        if (p.completed === true) tutorialCompleted.add(r.install_hash)
      } else if (r.event_name === 'stage_start' || r.event_name === 'stage_end') {
        const st = Number(p.stage || 0)
        if (st > 0) {
          const entry = stages.get(st) || { stage: st, started: 0, completed: 0, failed: 0, abandoned: 0 }
          if (r.event_name === 'stage_start') entry.started++
          else if (p.abandoned === true) entry.abandoned++
          else if (p.won === true) entry.completed++
          else entry.failed++
          stages.set(st, entry)
        }
      } else if (r.event_name === 'match_completed' && Number(p.durationSec) > 0) {
        matchDurationSum += Number(p.durationSec)
        matchDurationCount++
      } else if (r.event_name === 'hero_deployed' && p.unitId) {
        heroPicks.set(p.unitId, (heroPicks.get(p.unitId) || 0) + 1)
      } else if (r.event_name === 'hero_upgraded') {
        upgradesCount++
      } else if (r.event_name === 'hero_evolved') {
        evolutionsCount++
      } else if (r.event_name === 'product_view' && p.productId) {
        productViews.set(p.productId, (productViews.get(p.productId) || 0) + 1)
      } else if (r.event_name === 'real_iap_completed') {
        iapCompleted++
      } else if (r.event_name === 'perf_snapshot') {
        if (Number(p.fps) > 0) { perfFpsSum += Number(p.fps); perfCount++ }
        if (Number(p.p95Ms) > 0) perfP95Sum += Number(p.p95Ms)
        if (Number(p.tempC) > 0) perfTempSum += Number(p.tempC)
        if (Number(p.errors) > 0) perfCrashes += Number(p.errors)
      }
    }

    const totalInstalls = installs.size
    let d1 = 0, d7 = 0, d30 = 0
    for (const info of installs.values()) {
      for (const day of info.days) {
        if (day >= info.firstDay + 1) { d1++; break }
      }
      for (const day of info.days) {
        if (day >= info.firstDay + 7) { d7++; break }
      }
      for (const day of info.days) {
        if (day >= info.firstDay + 30) { d30++; break }
      }
    }

    const pct = (n, d) => (d > 0 ? Math.round((n / d) * 1000) / 10 : 0)
    return {
      status: 200,
      body: {
        dataOrigin: requestedOrigin,
        totalEvents: rows.length,
        uniqueInstalls: totalInstalls,
        retention: {
          d1Percent: pct(d1, totalInstalls),
          d7Percent: pct(d7, totalInstalls),
          d30Percent: pct(d30, totalInstalls),
        },
        tutorial: {
          startedInstalls: tutorialStarted.size,
          completedInstalls: tutorialCompleted.size,
          completionRatePercent: pct(tutorialCompleted.size, tutorialStarted.size),
        },
        matchDurationAvgSec: matchDurationCount > 0 ? Math.round((matchDurationSum / matchDurationCount) * 10) / 10 : 0,
        progression: { upgradesCount, evolutionsCount },
        stageFunnel: Array.from(stages.values()).sort((a, b) => a.stage - b.stage),
        heroUsage: Object.fromEntries(heroPicks),
        storeProductViews: Object.fromEntries(productViews),
        completedRealIapCount: iapCompleted,
        performance: {
          samples: perfCount,
          avgFps: perfCount > 0 ? Math.round((perfFpsSum / perfCount) * 10) / 10 : 0,
          avgP95Ms: perfCount > 0 ? Math.round((perfP95Sum / perfCount) * 10) / 10 : 0,
          avgTempC: perfCount > 0 ? Math.round((perfTempSum / perfCount) * 10) / 10 : 0,
          reportedErrors: perfCrashes,
        },
      },
    }
  }

  return { ingestEvents, getSummary }
}

module.exports = {
  createAnalyticsHandlers,
  sanitizePayloadObject,
  ALLOWED_ORIGINS,
  ALLOWED_EVENTS,
}
