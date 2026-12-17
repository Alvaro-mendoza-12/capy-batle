import * as T from 'three';
import { GLTFExporter } from 'three/addons/exporters/GLTFExporter.js';
import { landscape, brasa, pose, walkClip, bridge, featherAt } from './escena.js';

const host = document.querySelector('main');
const renderer = new T.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
renderer.setPixelRatio(Math.min(1.5, devicePixelRatio));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = T.PCFShadowMap;
renderer.toneMapping = T.ACESFilmicToneMapping;
host.prepend(renderer.domElement);
const canvas = renderer.domElement;
const scene = new T.Scene();
const camera = new T.PerspectiveCamera(51, 16/9, .055, 105);
const sky = new T.HemisphereLight(0xfff2d7, 0x74815b, 2.1);
const sun = new T.DirectionalLight(0xffecbf, 2.8);
sun.target.position.set(0, 0, -16);
sun.castShadow = true;
sun.shadow.mapSize.set(1024, 1024);
Object.assign(sun.shadow.camera, {left:-13,right:13,top:15,bottom:-15,near:1,far:39});
sun.shadow.normalBias = .035;
scene.add(sky, sun, sun.target);
const world = landscape();
const mage = brasa();
scene.add(world.root, mage.root);

const edge = new T.Mesh(new T.PlaneGeometry(44, 3.3), new T.MeshBasicMaterial({
  color: 0xcb8bc9, opacity: .17, transparent: true, side:T.DoubleSide, depthWrite:false,
}));
edge.name = 'Borde de tormenta · referencia visual';
scene.add(edge);
const spell = new T.Mesh(new T.IcosahedronGeometry(.108, 1),
  new T.MeshBasicMaterial({color:0xffbd58}));
scene.add(spell);
const spellFrom = new T.Vector3(), spellDirection = new T.Vector3();
const mapBrasa = document.querySelector('#map-brasa');
const mapFeather = document.querySelector('#map-feather');
const status = document.querySelector('output');
const keys = new Set();
const move = new T.Vector2();
const cameraAim = new T.Vector3();
let yaw, tilt, heading, time, travel, jumpAt, castAt, hasFeather;
let night = false, clean = false, tourTime = null, preview = null;
let drag = null;
let frameRequest;

function light(dusk) {
  night = dusk;
  const air = dusk ? 0xc58980 : 0x9dcac6;
  scene.background = new T.Color(air);
  scene.fog = new T.FogExp2(air, dusk ? .040 : .027);
  sun.position.set(-10, dusk ? 5 : 15, dusk ? -26 : -7);
  sun.color.setHex(dusk ? 0xffa266 : 0xffedcb);
  sun.intensity = dusk ? 3.25 : 2.75;
  sky.color.setHex(dusk ? 0xcab7df : 0xf0f8ff);
  sky.groundColor.setHex(dusk ? 0x986e75 : 0x8b956e);
  sky.intensity = dusk ? 1.38 : 1.95;
  renderer.toneMappingExposure = dusk ? .96 : 1.08;
  document.querySelector('#time').textContent = dusk ? 'Día' : 'Ocaso';
}

function reset() {
  mage.root.position.set(0, 0, -11.6);
  heading = Math.PI;
  yaw = 0;
  tilt = .28;
  time = travel = 0;
  jumpAt = castAt = -10;
  hasFeather = false;
  world.feather.visible = true;
  status.textContent = 'WASD · arrastra para girar · Espacio · clic para lanzar';
}

function hidden(value) {
  clean = value;
  host.querySelectorAll('header, output, footer, aside, #map').forEach(el => { el.hidden = clean; });
}

function jump() {
  if (time - jumpAt >= .8) jumpAt = time;
}

function launch() {
  if (time - castAt < .65) return;
  castAt = time;
  spellDirection.set(Math.sin(heading), 0, Math.cos(heading));
  spellFrom.copy(mage.root.position).addScaledVector(spellDirection, .57);
  spellFrom.y += 1.11;
}

function startTour() {
  preview = null;
  reset();
  tourTime = 0;
}

function fording(x,z) {
  return Math.abs(z - bridge.z) < bridge.river / 2 && Math.abs(x) > bridge.width / 2;
}

function drive(dt) {
  move.set(0, 0);
  let speed = 2.6;
  if (tourTime !== null) {
    tourTime += dt;
    const t = tourTime;
    yaw = t < 3 ? Math.sin(t * Math.PI / 3) * .99 : 0;
    if (t >= 2 && t < 12) {
      move.set(t > 7 ? .10 : 0, -1);
      speed = 1.12;
    }
    if (t >= 5.25 && t < 5.25 + dt) jump();
    if (t >= 9.9 && t < 9.9 + dt) launch();
    if (t > 13) tourTime = null;
  } else {
    const right = Number(keys.has('KeyD')) - Number(keys.has('KeyA'));
    const forward = Number(keys.has('KeyW')) - Number(keys.has('KeyS'));
    move.set(right * Math.cos(yaw) - forward * Math.sin(yaw),
      -right * Math.sin(yaw) - forward * Math.cos(yaw));
  }
  const p = mage.root.position;
  if (fording(p.x, p.z)) speed *= .62;
  if (move.lengthSq() > 0) {
    move.normalize().multiplyScalar(speed * dt);
    heading = Math.atan2(move.x, move.y);
    const nextZ = T.MathUtils.clamp(p.z + move.y, -30, -7);
    const crossesRail = Math.abs(nextZ - bridge.z) < bridge.length / 2 - .12 &&
      Math.abs(p.z - bridge.z) < bridge.length / 2 - .12 &&
      Math.abs(p.x + move.x) > 1.40 && Math.abs(p.x + move.x) < 1.97;
    const nextX = crossesRail ? p.x : T.MathUtils.clamp(p.x + move.x, -9, 9);
    travel += Math.hypot(nextX - p.x, nextZ - p.z);
    p.set(nextX, p.y, nextZ);
  }
  mage.root.rotation.y = heading;
  const age = time - jumpAt;
  const leap = age < .8 ? Math.sin(age * Math.PI / .8) : 0;
  p.y = .54 * leap - (fording(p.x,p.z) ? .095 : 0);
  if (!hasFeather && Math.hypot(p.x - featherAt.x, p.z - featherAt.z) < .58) {
    hasFeather = true;
    status.textContent = 'Pluma de viento recogida';
  }
  const cast = time - castAt;
  pose(mage, travel, time, move.lengthSq() > 0, cast < .36 ? Math.sin(cast / .36 * Math.PI) : 0, leap);
  spell.visible = cast < .65;
  if (spell.visible) spell.position.copy(spellFrom).addScaledVector(spellDirection, 6.7 * cast);
}

function resize() {
  const { clientWidth, clientHeight } = host;
  renderer.setSize(clientWidth, clientHeight, false);
  camera.aspect = clientWidth / clientHeight;
  camera.updateProjectionMatrix();
}

function renderStep(dt) {
  time += dt;
  if (preview) {
    mage.root.position.set(0, 0, -16);
    mage.root.rotation.y = 0;
    pose(mage, preview.progress * .88, preview.progress * .8, preview.walk);
    camera.position.set(Math.sin(preview.angle) * 2.80, 1.28, -16 + Math.cos(preview.angle) * 2.80);
    camera.lookAt(0, .78, -16);
    world.root.visible = edge.visible = spell.visible = false;
  } else {
    world.root.visible = edge.visible = true;
    drive(dt);
    world.feather.visible = !hasFeather;
    mapBrasa.setAttribute('cx', mage.root.position.x);
    mapBrasa.setAttribute('cy', -mage.root.position.z);
    mapFeather.setAttribute('visibility', hasFeather ? 'hidden' : 'visible');
    world.feather.position.y = featherAt.y + .09 * Math.sin(time * 4);
    world.feather.rotation.set(.12, time * 1.5, -.37);
    for (const { ripple, x } of world.ripples) {
      ripple.position.x = ((x + 21 + time * .55) % 42) - 21;
    }
    edge.position.set(0, 1.63, -33 + Math.min(4, time * .17));
    cameraAim.copy(mage.root.position);
    cameraAim.y += .93;
    camera.position.copy(cameraAim).add(new T.Vector3(Math.sin(yaw) * 3.18, .24 + tilt * 2.65, Math.cos(yaw) * 3.18));
    camera.lookAt(cameraAim);
  }
  renderer.render(scene, camera);
}

function loop(now) {
  const dt = Math.min(.05, (now - previous) / 1000);
  previous = now;
  renderStep(dt);
  frameRequest = requestAnimationFrame(loop);
}

const actions = {
  KeyH: () => hidden(!clean), KeyL: () => light(!night), KeyR: startTour,
  Space: jump, KeyF: launch,
};
window.addEventListener('keydown', e => {
  if (e.code === 'Space' && e.target instanceof HTMLButtonElement) return;
  if (actions[e.code] || ['KeyW','KeyA','KeyS','KeyD'].includes(e.code)) e.preventDefault();
  keys.add(e.code);
  if (!e.repeat) actions[e.code]?.();
});
window.addEventListener('keyup', e => keys.delete(e.code));
window.addEventListener('blur', () => keys.clear());
canvas.addEventListener('pointerdown', e => {
  drag = {x:e.clientX,y:e.clientY,moved:false};
  canvas.setPointerCapture(e.pointerId);
});
canvas.addEventListener('pointermove', e => {
  if (!drag) return;
  const dx = e.clientX - drag.x, dy = e.clientY - drag.y;
  drag.moved ||= Math.abs(dx) + Math.abs(dy) > 1;
  yaw -= dx * .008;
  tilt = T.MathUtils.clamp(tilt + dy * .005, .04, .97);
  drag.x = e.clientX;
  drag.y = e.clientY;
});
canvas.addEventListener('pointerup', () => {
  if (drag && !drag.moved) launch();
  drag = null;
});
canvas.addEventListener('pointercancel', () => { drag = null; });
for (const button of document.querySelectorAll('[data-key]')) {
  const key = button.dataset.key;
  button.onpointerdown = e => { button.setPointerCapture(e.pointerId); keys.add(key); };
  button.onlostpointercapture = () => keys.delete(key);
}
document.querySelector('#time').onclick = actions.KeyL;
document.querySelector('#tour').onclick = startTour;
document.querySelector('#hide').onclick = actions.KeyH;
document.querySelector('#jump').onclick = jump;
document.querySelector('#cast').onclick = launch;
window.addEventListener('resize', resize);
resize();
reset();
light(false);

let previous = performance.now();
frameRequest = requestAnimationFrame(loop);

// Local authoring and deterministic capture, available only with ?arte in the URL.
if (new URLSearchParams(location.search).has('arte')) {
  window.art = {
    stop() { cancelAnimationFrame(frameRequest); },
    tour(dusk, hide) { light(dusk); hidden(hide); startTour(); },
    step: renderStep,
    state() { return { position: mage.root.position.toArray(), hasFeather, night }; },
    pose(angle, progress, walk) {
      preview = { angle, progress, walk };
      hidden(true);
      light(false);
      renderStep(0);
    },
    async export(name) {
      const isMage = name === 'brasa';
      const model = isMage ? brasa() : landscape();
      const animations = isMage ? [walkClip(model)] : [];
      const data = await new GLTFExporter().parseAsync(model.root, { binary:true, animations });
      return Array.from(new Uint8Array(data));
    },
  };
}
