// node art/iora/build.mjs
// Builds Iora (body, bones and every movement) into assets/iora3d.bin and web/models/iora3d.bin. Plain Node, nothing to install.
import { writeBuddy } from '../kit/pack.mjs';
import { BONES, buildModel } from './model.mjs';
import { skeleton, settle } from './rig.mjs';
import { CLIPS } from './poses.mjs';

const m = buildModel();
writeBuddy({ name: 'Iora', file: 'iora3d.bin', bones: BONES, model: m, clips: CLIPS, skeleton, settle, soft: m.soft });
