// node art/rera/build.mjs
// Builds Rera (body, bones and every movement) into assets/rera3d.bin and web/models/rera3d.bin. Plain Node, nothing to install.
import { writeBuddy } from '../kit/pack.mjs';
import { BONES, buildModel } from './model.mjs';
import { skeleton, settle } from './rig.mjs';
import { CLIPS } from './poses.mjs';

const m = buildModel();
writeBuddy({ name: 'Rera', file: 'rera3d.bin', bones: BONES, model: m, clips: CLIPS, skeleton, settle, soft: m.soft, grain: 8192 });
