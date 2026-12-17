import * as T from 'three';

export const bridge = { x: 0, z: -16, width: 3.56, length: 3.68, river: 2.72 };
export const featherAt = new T.Vector3(.43, .65, -18.48);

const palette = {
  meadow: 0x749553, moss: 0x46683f, leaf: 0x658c47, lime: 0xa1ac50, bark: 0x69513f,
  earth: 0x9e8261, stone: 0xe0c89f, shadow: 0xa8997a, roof: 0x307e7d, dark: 0x384b56,
  water: 0x448d85, shallow: 0x68a696, foam: 0xc5e8d0, timber: 0x805744, plank: 0xc09468,
  amber: 0xfada75, petal: 0xe6aa55, lilac: 0xcbb1c5,
  fur: 0xa36b46, muzzle: 0xd89562, nose: 0x4e302a, eye: 0x302b2b, ivory: 0xffefd3,
  cloak: 0xa83c35, clothShadow: 0x693140, trim: 0xf0a747, crystal: 0xffa33c,
};
const materials = Object.fromEntries(Object.entries(palette).map(([name, color]) =>
  [name, new T.MeshStandardMaterial({ name, color, roughness: .86, flatShading: true })]));
materials.crystal.emissive.setHex(0xff6815);
materials.crystal.emissiveIntensity = .6;
materials.foam.emissive.setHex(0x448673);
materials.foam.emissiveIntensity = .32;

const shapes = {
  box: new T.BoxGeometry(), orb: new T.SphereGeometry(.5, 12, 8),
  rock: new T.IcosahedronGeometry(.5, 0), crown: new T.IcosahedronGeometry(.5, 1),
  post: new T.CylinderGeometry(.5, .5, 1, 10),
  roof: new T.ConeGeometry(.5, 1, 10),
  shard: new T.OctahedronGeometry(.5),
  island: new T.CylinderGeometry(.5, .08, 1, 7),
};

function part(parent, name, shape, material, x, y, z, w, h, d, rx = 0, ry = 0, rz = 0) {
  const mesh = new T.Mesh(shapes[shape], materials[material]);
  mesh.name = name;
  mesh.position.set(x, y, z);
  mesh.scale.set(w, h, d);
  mesh.rotation.set(rx, ry, rz);
  mesh.castShadow = mesh.receiveShadow = true;
  parent.add(mesh);
  return mesh;
}

function group(parent, name, x = 0, y = 0, z = 0) {
  const node = new T.Group();
  node.name = name;
  node.position.set(x, y, z);
  parent.add(node);
  return node;
}

function tower(parent, x, y, z, size = 1) {
  const t = group(parent, 'Torre del Viento', x, y, z);
  t.scale.setScalar(size);
  part(t, 'Basamento', 'post', 'shadow', 0, .18, 0, 1.84, .36, 1.84);
  part(t, 'Sillar marfil', 'post', 'stone', 0, 1.9, 0, 1.55, 3.45, 1.55);
  for (const height of [.45, 2.35, 3.52]) {
    part(t, 'Cornisa', 'post', 'shadow', 0, height, 0, 1.67, .14, 1.67);
  }
  for (let side = 0; side < 4; side++) {
    const face = group(t, 'Saetera');
    face.rotation.y = side * Math.PI / 2;
    part(face, 'Vano', 'box', 'dark', 0, 2.87, .753, .19, .56, .05);
    part(face, 'Dintel', 'box', 'shadow', 0, 3.19, .775, .30, .07, .11);
  }
  part(t, 'Chapitel turquesa', 'roof', 'roof', 0, 4.18, 0, 1.94, 1.28, 1.94);
  part(t, 'Remate de latón', 'shard', 'amber', 0, 4.9, 0, .17, .37, .17);
}

export function landscape() {
  const root = new T.Group();
  root.name = 'Río Ámbar';
  let seed = 491;
  const random = () => {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    return seed / 4294967296;
  };
  const banks = group(root, 'Suelo y orillas');
  for (const s of [-1, 1]) {
    part(banks, 'Terraza de pradera', 'box', 'meadow', 0, -.52, bridge.z + s * 11.68, 42, 1.04, 20.64);
    part(banks, 'Estrato de ribera', 'box', 'earth', 0, -.12, bridge.z + s * 1.63, 42, .16, .54);
  }
  const ford = group(root, 'Vado este', 4.2, 0, bridge.z);
  part(ford, 'Lecho somero', 'box', 'shallow', 0, -.105, 0, 2, .045, bridge.river);
  for (let i = 0; i < 7; i++) {
    part(ford, 'Canto bajo el agua', 'rock', 'shadow', (random() - .5) * 1.4, -.068, -1.16 + i * .38, .52, .065, .33);
  }
  const river = group(root, 'Corriente y espuma', 0, 0, bridge.z);
  part(river, 'Lámina de agua', 'box', 'water', 0, -.15, 0, 42, .07, bridge.river);
  const ripples = [];
  for (let i = 0; i < 42; i++) {
    const x = random() * 39 - 19.5;
    const z = (random() - .5) * 2.5;
    const ripple = part(river, 'Espuma', 'box', 'foam', x, -.077, z, .24 + random() * .9, .004, .018);
    ripple.castShadow = false;
    ripples.push({ ripple, x });
  }
  const deck = group(root, 'Puente sur · tablero y barandillas', 0, 0, bridge.z);
  const { width, length } = bridge;
  part(deck, 'Losa', 'box', 'timber', 0, -.112, 0, width, .19, length);
  for (let i = 0; i < 17; i++) {
    part(deck, 'Dovela de madera', 'box', i % 4 === 0 ? 'earth' : 'plank',
      0, -.023, (i + .5) * length / 17 - length / 2, width, .046, length / 17 - .011);
  }
  for (const x of [-1.69, 1.69]) {
    part(deck, 'Pasamanos', 'box', 'timber', x, .73, 0, .115, .105, length);
    part(deck, 'Listón', 'box', 'timber', x, .32, 0, .072, .055, length);
    for (const z of [-1.72, -.86, 0, .86, 1.72]) {
      part(deck, 'Pilar', 'box', 'timber', x, .32, z, .14, .83, .14);
      part(deck, 'Tapa de latón', 'box', 'amber', x, .761, z, .17, .044, .17);
    }
  }
  const ruins = group(root, 'Ruinas', -2.9, 0, -23);
  for (const x of [-1.1, 1.1]) {
    for (let i = 0; i < 5; i++) {
      part(ruins, 'Pilastra', 'box', i % 3 ? 'stone' : 'shadow', x, .155 + i * .307, 0, .46, .30, .58);
    }
  }
  for (let i = 0; i <= 10; i++) {
    const angle = Math.PI * i / 10;
    part(ruins, 'Dovela de arco', 'box', 'stone', Math.cos(angle) * 1.1, 1.52 + Math.sin(angle) * 1.1,
      0, .45, .33, .57, 0, 0, angle);
  }
  tower(root, 4.8, 0, -27);
  const trail = group(root, 'Senderos');
  for (let i = 0; i < 32; i++) {
    const z = -26 + i * .52;
    if (Math.abs(z - bridge.z) < 1.94) continue;
    part(trail, 'Piedra de camino', 'crown', 'earth', (random() - .5) * .31, -.022, z, 2.43, .05, .96);
  }
  const vegetation = group(root, 'Vegetación · troncos y copas');
  for (const [x, z, size] of [[-3.05,-12.4,1.1],[5.6,-12.1,1.02],[-5.8,-20,.86],[-9,-25,1.15],[8.5,-22,.91],[11,-10,.94],[-12,-11,1.2]]) {
    const tree = group(vegetation, 'Sauce de ribera', x, 0, z);
    tree.scale.setScalar(size);
    part(tree, 'Tronco', 'post', 'bark', 0, .86, 0, .32, 1.72, .31);
    for (const side of [-1, 1]) {
      part(tree, 'Rama', 'post', 'bark', side * .31, 1.29, 0, .18, 1.03, .18, 0, 0, -side * .58);
    }
    for (let i = 0; i < 7; i++) {
      const a = i * 2.4;
      part(tree, 'Copa', 'crown', ['moss','leaf','lime'][i % 3],
        .66 * Math.cos(a), 1.75 + random() * .69, .63 * Math.sin(a), 1.60, 1.15, 1.5, 0, a);
    }
  }
  const flowers = group(root, 'Flores, hierba y juncos');
  for (let i = 0; i < 150; i++) {
    const x = (1.7 + random() * 13) * (i % 2 ? 1 : -1);
    const z = bridge.z + (1.46 + random() * 11) * (i % 4 < 2 ? 1 : -1);
    const h = .13 + random() * .33;
    part(flowers, 'Hoja', 'shard', i % 3 ? 'moss' : 'lime', x, h * .39, z, .075, h, .035, 0, 0, .3);
    if (i % 3 === 0) {
      part(flowers, 'Flor silvestre', 'crown', i % 2 ? 'petal' : 'lilac', x - .047, h * .78, z, .15, .068, .15);
    }
  }
  const horizon = group(root, 'Islas del horizonte');
  for (const [x,y,z,s] of [[-16,1,-43,1],[18,5,-61,1.23],[-27,7,-67,.65],[3,8,-83,.55]]) {
    const island = group(horizon, 'Isla suspendida', x,y,z);
    island.scale.setScalar(s);
    part(island,'Raíz de roca','island','dark',0,-2.2,0,10,4.5,6);
    part(island,'Cima','crown','moss',0,.01,0,10,.79,6);
    tower(island, 0, .38, 0, .85);
    tower(island, -2.4, .33, .5, .5);
  }
  const feather = group(root, 'Pluma coleccionable', ...featherAt.toArray());
  for (let i = 0; i < 7; i++) {
    for (const s of [-1, 1]) {
      part(feather, 'Barba', 'shard', i % 2 ? 'amber' : 'ivory', s * .055, i * .046 - .15, 0,
        .14 - Math.abs(i - 3) * .013, .094, .05, 0, 0, -s * .60);
    }
  }
  part(feather, 'Raquis', 'box', 'amber', 0,-.019,0,.018,.37,.018);
  return { root, ripples, feather };
}

export function brasa() {
  const root = new T.Group();
  root.name = 'Brasa';
  const torso = group(root, 'Torso', 0, .62, 0);
  const p = (...args) => part(torso, ...args);
  p('Lomo', 'orb', 'fur', 0, .02, 0, .78, .75, 1.03);
  p('Chal', 'orb', 'clothShadow', 0, .18, -.02, .83, .53, .85);
  p('Cuello dorado', 'orb', 'trim', 0, .30, .25, .74, .21, .56);
  const cape = group(torso, 'Pivote capa', 0, .34, -.34);
  for (let i = -2; i <= 2; i++) {
    part(cape, 'Paño de capa', 'box', i % 2 ? 'cloak' : 'clothShadow', i * .137, -.24, -.14,
      .147, .57 - Math.abs(i) * .055, .048, .44, 0, i * .098);
    part(cape, 'Borde bordado', 'box', 'trim', i * .137, -.452 + Math.abs(i) * .025, -.249,
      .145, .036, .056, .44, 0, i * .098);
  }
  const head = group(torso, 'Cabeza', 0, .44, .35);
  const face = (...args) => part(head, ...args);
  face('Cráneo', 'orb', 'fur', 0, 0, 0, .66, .55, .67);
  face('Hocico ancho', 'orb', 'muzzle', 0, -.12, .24, .52, .29, .45);
  face('Nariz', 'orb', 'nose', 0, -.085, .422, .207, .096, .094);
  face('Boca', 'orb', 'nose', 0, -.18, .416, .17, .034, .052);
  const eyes = [], ears = [];
  for (const s of [-1, 1]) {
    const ear = group(head, s > 0 ? 'Oreja derecha' : 'Oreja izquierda', s * .256, .238, -.072);
    ears.push(ear);
    part(ear, 'Oreja', 'orb', 'fur', 0, 0, 0, .158, .19, .105, 0, 0, s * -.24);
    part(ear, 'Interior', 'orb', 'muzzle', 0, 0, .038, .099, .12, .043);
    const eye = group(head, s > 0 ? 'Ojo derecho' : 'Ojo izquierdo', s * .23, .022, .222);
    eyes.push(eye);
    part(eye,'Pupila','orb','eye',0,0,0,.081,.091,.061,0,s * .43);
    part(eye,'Brillo','orb','ivory',.013,.02,.026,.019,.02,.016);
    face('Incisivo', 'box', 'ivory', s * .03, -.196, .436, .049, .041, .025);
  }
  face('Ala del sombrero','post','clothShadow',0,.252,-.03,.89,.072,.70,0,0,-.11);
  face('Copa del sombrero','roof','cloak',-.043,.432,-.08,.62,.51,.57,-.15,0,.19);
  face('Cinta', 'post', 'trim', -.013,.297,-.052,.575,.077,.505,0,0,-.11);
  face('Broche', 'shard', 'amber', 0,.301,.251,.118,.124,.07);
  const focus = group(torso, 'Anclaje del foco', -.40, -.21, .29);
  part(focus,'Vara','post','timber',-.075,.32,.068,.063,.85,.063,0,0,.19);
  part(focus,'Ascua','shard','crystal',-.153,.789,.068,.22,.32,.19,0,.5);
  const feet = [], thighs = [];
  for (const z of [-.32,.32]) {
    for (const x of [-.246,.246]) {
      const foot = group(root, 'Pata '+feet.length, x,0,z);
      part(foot,'Pelaje','orb','fur',0,.245,0,.235,.49,.243);
      part(foot,'Apoyo','orb','nose',0,.087,.055,.226,.174,.315);
      feet.push(foot);
      thighs.push(part(foot,'Muslo','orb','fur',0,.36,0,.23,.40,.23));
    }
  }
  return { root, torso, head, eyes, ears, cape, focus, feet, thighs };
}

export const stride = .44;
export const cycle = .8;

const legAxis = new T.Vector3(0, 1, 0);
const legSpan = new T.Vector3();

export function pose(mage, travel, clock, moving, charge = 0, leap = 0) {
  const theta = travel / (stride * 2) * Math.PI * 2;
  const wave = moving ? Math.sin(theta * 2) : Math.sin(clock * 3);
  mage.torso.position.y = .62 + wave * (moving ? .017 : .009);
  mage.head.rotation.x = wave * .035 - .21 * charge;
  mage.ears.forEach((ear, i) => { ear.rotation.z = (.06 * wave + .16 * leap) * (i ? 1 : -1); });
  mage.cape.rotation.x = .15 + .18 * charge + .22 * leap + .068 * Math.sin((moving ? theta : clock) - .8);
  mage.focus.rotation.x = -1.05 * charge + .12 * wave;
  mage.eyes.forEach(eye => { eye.scale.y = clock % 3.8 > 3.67 ? .19 : 1; });
  mage.feet.forEach((foot, i) => {
    const phase = ((travel / (2 * stride) + ([0,3].includes(i) ? 0 : .5)) % 1 + 1) % 1;
    const support = phase < .5;
    const swing = (phase - .5) * 2;
    foot.position.y = moving && !support ? Math.sin(Math.PI * swing) * .125 : 0;
    foot.position.y += leap * (i < 2 ? .095 : .14);
    foot.position.z = (i < 2 ? -.32 : .32) +
      (moving ? (support ? .5 - phase * 2 : -.5 + swing) * stride : 0);
    const thigh = mage.thighs[i];
    legSpan.set(foot.position.x * -.22, mage.torso.position.y - .23 - foot.position.y,
      (i < 2 ? -.26 : .26) - foot.position.z);
    thigh.position.copy(legSpan).multiplyScalar(.5);
    thigh.position.y += .23;
    thigh.scale.y = legSpan.length() + .24;
    thigh.quaternion.setFromUnitVectors(legAxis, legSpan.normalize());
  });
}

export function walkClip(mage) {
  const nodes = [mage.torso, mage.head, mage.cape, mage.focus, ...mage.ears, ...mage.eyes, ...mage.feet, ...mage.thighs];
  const times = Array.from({length:49}, (_, frame) => frame / 48 * cycle);
  const data = nodes.map(node => ({node, positions: [], rotations: [], scales: []}));
  times.forEach(time => {
    pose(mage, time / cycle * 2 * stride, time, true);
    for (const track of data) {
      track.positions.push(...track.node.position.toArray());
      track.rotations.push(...track.node.quaternion.toArray());
      track.scales.push(...track.node.scale.toArray());
    }
  });
  pose(mage, 0, 0, false);
  return new T.AnimationClip('Marcha en sitio', cycle, data.flatMap(track => [
    new T.VectorKeyframeTrack(track.node.uuid + '.position', times, track.positions),
    new T.QuaternionKeyframeTrack(track.node.uuid + '.quaternion', times, track.rotations),
    new T.VectorKeyframeTrack(track.node.uuid + '.scale', times, track.scales),
  ]));
}
