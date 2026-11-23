'use strict'

const crypto = require('node:crypto')
const { DatabaseSync } = require('node:sqlite')

/**
 * Lightweight SQLite adapter using Node 26 built-in node:sqlite,
 * exposing a clean repository interface AND compatible with NOVVIN's PostgreSQL tables.
 * In NOVVIN production (Ubuntu / PostgreSQL), the same SQL contracts map 1:1 to pg Pool.
 */
function createSqliteStore(dbPath = ':memory:') {
  const db = new DatabaseSync(dbPath)
  db.exec('PRAGMA journal_mode = WAL;')
  db.exec('PRAGMA foreign_keys = ON;')

  db.exec(`
    CREATE TABLE IF NOT EXISTS capy_battle_users (
      id TEXT PRIMARY KEY,
      display_name TEXT NOT NULL,
      avatar_url TEXT NOT NULL DEFAULT '',
      suspended INTEGER NOT NULL DEFAULT 0
    );

    CREATE TABLE IF NOT EXISTS capy_battle_sso_requests (
      id TEXT PRIMARY KEY,
      client_id TEXT NOT NULL,
      redirect_uri TEXT NOT NULL,
      code_challenge TEXT NOT NULL,
      state TEXT NOT NULL,
      nonce TEXT NOT NULL,
      scopes TEXT NOT NULL,
      status TEXT NOT NULL DEFAULT 'pending',
      code_hash TEXT,
      approved_by_user_id TEXT,
      expires_at_ms INTEGER NOT NULL,
      consumed_at_ms INTEGER,
      created_at_ms INTEGER NOT NULL
    );

    CREATE TABLE IF NOT EXISTS capy_battle_game_sessions (
      access_hash TEXT NOT NULL UNIQUE,
      refresh_hash TEXT PRIMARY KEY,
      novvin_user_id TEXT NOT NULL,
      scopes TEXT NOT NULL,
      access_expires_at_ms INTEGER NOT NULL,
      refresh_expires_at_ms INTEGER NOT NULL
    );

    CREATE TABLE IF NOT EXISTS capy_battle_player_links (
      novvin_user_id TEXT PRIMARY KEY,
      player_id TEXT NOT NULL UNIQUE,
      display_name TEXT NOT NULL DEFAULT '',
      avatar_source TEXT NOT NULL DEFAULT 'novvin',
      selected_avatar_id TEXT NOT NULL DEFAULT 'capi_archer',
      snapshot_json TEXT NOT NULL DEFAULT '{}',
      revision INTEGER NOT NULL DEFAULT 1,
      linked_at TEXT NOT NULL,
      updated_at TEXT NOT NULL
    );

    CREATE TABLE IF NOT EXISTS capy_battle_purchases (
      purchase_token_hash TEXT PRIMARY KEY,
      novvin_user_id TEXT NOT NULL,
      player_id TEXT NOT NULL,
      sku TEXT NOT NULL,
      order_id TEXT NOT NULL DEFAULT '',
      verification_mode TEXT NOT NULL DEFAULT 'google_play_product_v2',
      status TEXT NOT NULL DEFAULT 'verified',
      acknowledged INTEGER NOT NULL DEFAULT 0,
      granted_gems INTEGER NOT NULL DEFAULT 0,
      granted_gold INTEGER NOT NULL DEFAULT 0,
      granted_unit_id TEXT NOT NULL DEFAULT '',
      no_ads_unlocked INTEGER NOT NULL DEFAULT 0,
      is_first_recharge INTEGER NOT NULL DEFAULT 0,
      granted_at TEXT NOT NULL,
      refunded_at TEXT
    );
    CREATE INDEX IF NOT EXISTS idx_purchases_user_sku ON capy_battle_purchases (novvin_user_id, sku);

    CREATE TABLE IF NOT EXISTS google_play_rtdn_events (
      message_id TEXT PRIMARY KEY,
      package_name TEXT NOT NULL,
      notification_kind TEXT NOT NULL,
      notification_type INTEGER,
      purchase_token_hash TEXT,
      order_id_hash TEXT,
      product_id TEXT,
      status TEXT NOT NULL,
      result_json TEXT NOT NULL DEFAULT '{}',
      received_at TEXT NOT NULL,
      processed_at TEXT
    );

    CREATE TABLE IF NOT EXISTS capy_battle_integrity_challenges (
      challenge_id TEXT PRIMARY KEY,
      nonce_hash TEXT NOT NULL UNIQUE,
      novvin_user_id TEXT NOT NULL,
      player_id TEXT NOT NULL,
      purpose TEXT NOT NULL,
      expires_at_ms INTEGER NOT NULL,
      consumed_at_ms INTEGER,
      created_at_ms INTEGER NOT NULL
    );

    CREATE TABLE IF NOT EXISTS capy_battle_security_events (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      event_type TEXT NOT NULL,
      severity TEXT NOT NULL,
      novvin_user_id TEXT,
      player_id TEXT,
      details_json TEXT NOT NULL DEFAULT '{}',
      created_at TEXT NOT NULL
    );

    CREATE TABLE IF NOT EXISTS capy_battle_cloud_saves (
      novvin_user_id TEXT PRIMARY KEY,
      player_id TEXT NOT NULL UNIQUE,
      save_revision INTEGER NOT NULL DEFAULT 1,
      etag TEXT NOT NULL,
      hmac_integrity_tag TEXT NOT NULL,
      high_water_unix_utc INTEGER NOT NULL DEFAULT 0,
      signed_save_json TEXT NOT NULL,
      updated_at TEXT NOT NULL
    );

    CREATE TABLE IF NOT EXISTS capy_battle_cloud_save_archives (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      novvin_user_id TEXT NOT NULL,
      player_id TEXT NOT NULL,
      save_revision INTEGER NOT NULL,
      reason TEXT NOT NULL,
      signed_save_json TEXT NOT NULL,
      archived_at TEXT NOT NULL
    );

    CREATE TABLE IF NOT EXISTS capy_battle_analytics_events (
      id INTEGER PRIMARY KEY AUTOINCREMENT,
      install_hash TEXT NOT NULL,
      data_origin TEXT NOT NULL,
      event_name TEXT NOT NULL,
      event_utc_day INTEGER NOT NULL,
      session_id TEXT NOT NULL DEFAULT '',
      payload_json TEXT NOT NULL DEFAULT '{}',
      received_at TEXT NOT NULL
    );
    CREATE INDEX IF NOT EXISTS idx_analytics_origin_day ON capy_battle_analytics_events (data_origin, event_utc_day);
    CREATE INDEX IF NOT EXISTS idx_analytics_origin_install ON capy_battle_analytics_events (data_origin, install_hash);
  `)

  function recordSecurityEvent(eventType, severity, novvinUserId, playerId, details = {}) {
    db.prepare(`
      INSERT INTO capy_battle_security_events (event_type, severity, novvin_user_id, player_id, details_json, created_at)
      VALUES (?, ?, ?, ?, ?, ?)
    `).run(
      String(eventType || 'unknown').slice(0, 80),
      String(severity || 'info').slice(0, 16),
      novvinUserId || null,
      playerId || null,
      JSON.stringify(details || {}),
      new Date().toISOString(),
    )
  }

  function sha256Hex(value) {
    return crypto.createHash('sha256').update(String(value || ''), 'utf8').digest('hex')
  }

  return {
    db,
    sha256Hex,
    recordSecurityEvent,
    close: () => db.close(),
  }
}

module.exports = { createSqliteStore }
