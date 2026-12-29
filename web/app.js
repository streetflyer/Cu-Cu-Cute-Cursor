(function () {
  'use strict';

  const CFG = window.TTC_CONFIG || {};
  const { CatMotion, StickerViewport, loadModel, springStep, WRAP } = window.TTCEngine;

  // All 13 tiles matching the desktop app ("cat" opens tribute overlay; never spawns on stage or cursor).
  const CHARACTERS = [
    { id: 'cat', name: 'Cat', playable: false },
    {
      id: 'chiikawa', name: 'Chiikawa', playable: true, file: 'chiikawa3d.bin', inkRim: true,
      action: 'startle', actionLabel: 'Panic Cry!', stageScale: 162,
      coat: { base: 0xFFFDF9, mark: 0xFFFDF9, mark2: 0x372218, eye: 0x372218, pattern: 0 }
    },
    {
      id: 'hachiware', name: 'Hachiware', playable: true, file: 'hachiware3d.bin', inkRim: true,
      action: 'purr', actionLabel: 'Sparkle!', stageScale: 162,
      coat: { base: 0xFFFDF9, mark: 0x86B1C8, mark2: 0x372218, eye: 0x372218, pattern: 2 }
    },
    {
      id: 'usagiGreen', name: 'Usagi • Link', playable: true, file: 'usagiGreen3d.bin', inkRim: true,
      action: 'slash', actionLabel: 'Sword Slash!', stageScale: 152,
      coat: { base: 0xF9F1BE, mark: 0xF9C6CE, mark2: 0x372218, eye: 0x372218, pattern: 2 },
      darkCoat: { base: 0x4B5458, mark: 0x41494D, mark2: 0x121418, eye: 0xFF243B, pattern: 2, dark: true }
    },
    {
      id: 'usagi', name: 'Usagi', playable: true, file: 'usagi3d.bin', inkRim: true,
      action: 'dance', actionLabel: 'U-una-na Dance!', stageScale: 152,
      coat: { base: 0xF9F1BE, mark: 0xF9C6CE, mark2: 0x372218, eye: 0x372218, pattern: 2 }
    },
    {
      id: 'nyaoha', name: 'Nyaoha', playable: true, file: 'nyaoha3d.bin', inkRim: true,
      action: 'purr', actionLabel: 'Purr!', stageScale: 160,
      coat: { base: 0xD5EFBF, mark: 0x65B13C, mark2: 0x2A581B, eye: 0xE04B8B, pattern: 0 }
    },
    {
      id: 'rowlet', name: 'Rowlet', playable: true, file: 'rowlet3d.bin', inkRim: true,
      action: 'run', actionLabel: 'Spread Wings!', stageScale: 168,
      coat: { base: 0xEBC8A6, mark: 0x25AC79, mark2: 0xE47C41, eye: 0x2E2522, pattern: 0 }
    },
    {
      id: 'pikachu', name: 'Pikachu', playable: true, file: 'pikachu3d.bin', inkRim: true,
      action: 'pokeball', actionLabel: 'Poké Ball Dance!', stageScale: 148,
      coat: { base: 0xFFEA49, mark: 0x7D4221, mark2: 0xDC163B, eye: 0x171216, pattern: 0 }
    },
    {
      id: 'momonga', name: 'Momonga', playable: true, file: 'momonga3d.bin', inkRim: true,
      action: 'iyada', actionLabel: 'Iya Yada Yada!', stageScale: 142,
      coat: { base: 0xFFFFFF, mark: 0xB4DDFA, mark2: 0xFFC2D0, eye: 0x382127, pattern: 0 }
    },
    {
      id: 'shin', name: 'Shin-chan', playable: true, file: 'shin3d.bin', inkRim: true,
      action: 'hipdance', actionLabel: 'Hip Dance!', stageScale: 140,
      coat: { base: 0xF5B88A, mark: 0xD62835, mark2: 0xFFDA60, eye: 0x211B23, pattern: 0 }
    },
    {
      id: 'ciko', name: 'Ciko', playable: true, file: 'ciko3d.bin', inkRim: true,
      action: 'wave', actionLabel: 'Wave!', stageScale: 146,
      coat: { base: 0xDDD1F1, mark: 0x9182BD, mark2: 0xFAF6FD, eye: 0x2A2433, pattern: 2 }
    },
    {
      id: 'iora', name: 'Iora', playable: true, file: 'iora3d.bin', inkRim: true,
      action: 'giggle', actionLabel: 'Giggle!', stageScale: 138,
      coat: { base: 0xFDD8BD, mark: 0xF198B2, mark2: 0xCBB9EB, eye: 0x322126, pattern: 0 }
    },
    {
      id: 'rera', name: 'Rera', playable: true, file: 'rera3d.bin', inkRim: true,
      action: 'cast', actionLabel: 'Cast a Spell!', stageScale: 134,
      coat: { base: 0xFBD5B8, mark: 0x3E404C, mark2: 0x3569C4, eye: 0x2B1E22, pattern: 0 }
    },
    {
      id: 'ditto', name: 'Ditto', playable: true, file: 'ditto3d.bin', inkRim: true,
      action: 'transform', actionLabel: 'Transform! (•‿•)', stageScale: 164,
      coat: { base: 0xB68EE4, mark: 0x986FD0, mark2: 0xF18377, eye: 0x342118, pattern: 0 }
    }
  ];

  const PLAYABLE = CHARACTERS.filter((c) => c.playable);
  const DITTO_POOL = PLAYABLE.filter((c) => c.id !== 'ditto');
  const byId = Object.fromEntries(CHARACTERS.map((c) => [c.id, c]));

  const charGrid = document.getElementById('charGrid');
  const stageCanvas = document.getElementById('stageCanvas');
  const buddyCanvas = document.getElementById('buddyCanvas');
  const stageName = document.getElementById('stageName');
  const actionBtn = document.getElementById('actionBtn');
  const darkLinkBtn = document.getElementById('darkLinkBtn');
  const shadingBtn = document.getElementById('shadingBtn');
  const buddyBtn = document.getElementById('buddyBtn');
  const stageLoading = document.getElementById('stageLoading');
  const catOverlay = document.getElementById('catOverlay');
  const closeCatOverlay = document.getElementById('closeCatOverlay');
  const downloadBtn = document.getElementById('downloadBtn');
  const coffeeBtn = document.getElementById('coffeeBtn');
  const navX = document.getElementById('navX');
  const footerX = document.getElementById('footerX');
  const toastEl = document.getElementById('toast');

  let toastTimer = 0;
  function showToast(msg) {
    toastEl.textContent = msg;
    toastEl.classList.add('show');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toastEl.classList.remove('show'), 2800);
  }

  if (CFG.authorXUrl) { navX.href = CFG.authorXUrl; footerX.href = CFG.authorXUrl; }
  if (CFG.coffeeUrl) coffeeBtn.href = CFG.coffeeUrl;
  if (CFG.downloadUrl) {
    downloadBtn.href = CFG.downloadUrl;
    downloadBtn.setAttribute('download', CFG.downloadUrl.split('/').pop() || 'TheThingCursor-Windows.zip');
  } else {
    downloadBtn.addEventListener('click', (e) => {
      e.preventDefault();
      showToast('Download link coming soon — add your .exe URL in web/config.js');
    });
  }

  const CAT_ICON_SVG = `<svg class="char-thumb" viewBox="0 0 120 120" aria-hidden="true">
    <ellipse cx="60" cy="96" rx="44" ry="14" fill="#e9b53a"/>
    <path d="M83 85 Q100 81 102 68" fill="none" stroke="#ffffff" stroke-width="11" stroke-linecap="round"/>
    <path d="M35 55 L30 24 L51 38 A28 24 0 0 1 69 38 L90 24 L85 55 C92 65 90 84 78 91 C71 95 49 95 42 91 C30 84 28 65 35 55 Z" fill="#050505" stroke="#ffffff" stroke-width="6" stroke-linejoin="round"/>
    <path d="M83 85 Q100 81 102 68" fill="none" stroke="#050505" stroke-width="5.5" stroke-linecap="round"/>
    <circle cx="48" cy="60" r="6" fill="none" stroke="#e9b53a" stroke-width="2.6"/>
    <circle cx="72" cy="60" r="6" fill="none" stroke="#e9b53a" stroke-width="2.6"/>
  </svg>`;

  const cards = new Map();
  for (const ch of CHARACTERS) {
    const btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'char-card' + (!ch.playable ? ' cat-orig' : '');
    btn.dataset.id = ch.id;
    if (!ch.playable) {
      btn.innerHTML = `<span class="orig-tag">Original ↗</span>${CAT_ICON_SVG}<span class="char-name">Cat</span>`;
      btn.addEventListener('click', openCatTribute);
    } else {
      btn.innerHTML = `<img class="char-thumb" src="thumbs/${ch.id}.png" alt="${ch.name}" loading="lazy" /><span class="char-name">${ch.name}</span>`;
      btn.addEventListener('click', () => selectCharacter(ch.id));
    }
    charGrid.appendChild(btn);
    cards.set(ch.id, btn);
  }

  const state = {
    selectedId: 'usagiGreen',
    dittoFormId: 'ditto',
    dittoIndex: -1,
    darkLink: false,
    shading: true,
    buddyOn: true,
    catTributeOpen: false
  };

  function openCatTribute() {
    state.catTributeOpen = true;
    catOverlay.classList.add('open');
    cards.get('cat').classList.add('viewing');
  }
  function closeCatTribute() {
    state.catTributeOpen = false;
    catOverlay.classList.remove('open');
    cards.get('cat').classList.remove('viewing');
  }
  closeCatOverlay.addEventListener('click', closeCatTribute);

  let stageVP = null, buddyVP = null;
  try {
    stageVP = new StickerViewport(stageCanvas);
    buddyVP = new StickerViewport(buddyCanvas);
  } catch (err) {
    console.error(err);
    showToast('WebGL2 is required for live 3D preview.');
    return;
  }

  // Crisp HiDPI sizing with exact CSS pixel parity (no blurry scaling!)
  let dpr = Math.min(window.devicePixelRatio || 1, 2);
  let stageCssW = 560, stageCssH = 460;
  function resizeCanvases() {
    dpr = Math.min(window.devicePixelRatio || 1, 2);
    const rect = stageCanvas.getBoundingClientRect();
    stageCssW = Math.max(260, rect.width);
    stageCssH = Math.max(260, rect.height);
    stageCanvas.width = Math.round(stageCssW * dpr);
    stageCanvas.height = Math.round(stageCssH * dpr);
    buddyCanvas.width = Math.round(260 * dpr);
    buddyCanvas.height = Math.round(260 * dpr);
  }
  resizeCanvases();
  if (window.ResizeObserver) new ResizeObserver(resizeCanvases).observe(stageCanvas);
  window.addEventListener('resize', resizeCanvases);

  const stage = {
    body: null, motion: null, clip: 'idle', t: 0, actionLeft: 0,
    angle: { x: -0.22, v: 0 }, aim: -0.22,
    dragging: false, moved: false, dragX: 0, dragAim: 0, lookTarget: 0
  };

  // Smooth Brain-inspired physics for the web cursor buddy (hysteresis + phase-matched walk/run + sit transition!)
  const buddy = {
    body: null, motion: null,
    x: window.innerWidth * 0.52, y: window.innerHeight * 0.48,
    vx: 0, vy: 0,
    mouseX: window.innerWidth * 0.52, mouseY: window.innerHeight * 0.48,
    mouseSeen: false, lastMoveAt: 0,
    mode: 'idle', // idle | walk | run | sit | sit_loop | action
    angle: { x: -0.16, v: 0 }, aim: -0.16,
    clip: 'idle', t: 0, actionLeft: 0
  };

  function activeRenderMeta() {
    if (state.selectedId === 'ditto' && state.dittoFormId !== 'ditto') return byId[state.dittoFormId];
    return byId[state.selectedId];
  }
  function activeCoat(meta) {
    if (meta.id === 'usagiGreen' && state.darkLink) return meta.darkCoat;
    return meta.coat;
  }

  function updateHud() {
    const sel = byId[state.selectedId];
    for (const [id, el] of cards) el.classList.toggle('selected', id === state.selectedId);
    stageName.textContent = (state.selectedId === 'ditto' && state.dittoFormId !== 'ditto')
      ? ('Ditto → ' + byId[state.dittoFormId].name + ' (•‿•)')
      : sel.name;
    actionBtn.textContent = sel.actionLabel;
    darkLinkBtn.style.display = state.selectedId === 'usagiGreen' ? '' : 'none';
    darkLinkBtn.classList.toggle('active', state.darkLink);
    shadingBtn.textContent = state.shading ? 'Shading: ON' : 'Shading: OFF';
    shadingBtn.classList.toggle('active', state.shading);
    buddyBtn.textContent = state.buddyOn ? 'Cursor Buddy: ON' : 'Cursor Buddy: OFF';
    buddyBtn.classList.toggle('active', state.buddyOn);
    buddyCanvas.style.display = state.buddyOn ? '' : 'none';
  }

  let loadSeq = 0;
  async function syncBodies() {
    const seq = ++loadSeq;
    const meta = activeRenderMeta();
    stageLoading.classList.add('show');
    try {
      const b = await loadModel(meta);
      if (seq !== loadSeq) return;
      stage.body = b; stage.motion = new CatMotion(b); stage.clip = 'idle'; stage.t = 0; stage.actionLeft = 0;
      buddy.body = b; buddy.motion = new CatMotion(b); buddy.clip = 'idle'; buddy.mode = 'idle'; buddy.t = 0; buddy.actionLeft = 0;
    } catch (e) {
      console.error('Model load failed:', meta.id, e);
      showToast('Could not load ' + meta.name);
    } finally {
      if (seq === loadSeq) stageLoading.classList.remove('show');
    }
  }

  async function selectCharacter(id) {
    const meta = byId[id];
    if (!meta || !meta.playable) { openCatTribute(); return; }
    closeCatTribute();
    state.selectedId = id;
    if (id !== 'ditto') { state.dittoFormId = 'ditto'; state.dittoIndex = -1; }
    updateHud();
    await syncBodies();
  }

  async function triggerStageAction() {
    if (state.catTributeOpen) closeCatTribute();
    const sel = byId[state.selectedId];
    if (state.selectedId === 'ditto') {
      state.dittoIndex = (state.dittoIndex + 1) % (DITTO_POOL.length + 1);
      state.dittoFormId = state.dittoIndex < DITTO_POOL.length ? DITTO_POOL[state.dittoIndex].id : 'ditto';
      updateHud();
      await syncBodies();
      return;
    }
    if (!stage.body) return;
    const clipName = stage.body.clips[sel.action] ? sel.action : 'purr';
    const c = stage.body.clips[clipName];
    stage.clip = clipName;
    stage.t = 0;
    stage.actionLeft = Math.max(1.3, c.seconds);
    if (clipName === 'hipdance') stage.aim = stage.angle.x + WRAP(Math.PI - stage.angle.x);
  }

  actionBtn.addEventListener('click', triggerStageAction);
  darkLinkBtn.addEventListener('click', () => { state.darkLink = !state.darkLink; updateHud(); });
  shadingBtn.addEventListener('click', () => { state.shading = !state.shading; updateHud(); });
  buddyBtn.addEventListener('click', () => { state.buddyOn = !state.buddyOn; updateHud(); });

  stageCanvas.addEventListener('pointerdown', (e) => {
    stage.dragging = true; stage.moved = false; stage.dragX = e.clientX; stage.dragAim = stage.aim;
    stageCanvas.setPointerCapture(e.pointerId);
  });
  stageCanvas.addEventListener('pointermove', (e) => {
    if (!stage.dragging) return;
    const dx = e.clientX - stage.dragX;
    if (Math.abs(dx) > 5) stage.moved = true;
    if (stage.moved) stage.aim = stage.dragAim + dx / 85;
  });
  stageCanvas.addEventListener('pointerup', (e) => {
    if (stage.dragging && !stage.moved) triggerStageAction();
    stage.dragging = false;
    if (stageCanvas.hasPointerCapture(e.pointerId)) stageCanvas.releasePointerCapture(e.pointerId);
  });

  window.addEventListener('mousemove', (e) => {
    buddy.mouseX = e.clientX;
    buddy.mouseY = e.clientY;
    if (!buddy.mouseSeen) {
      buddy.x = e.clientX + 64;
      buddy.y = e.clientY + 48;
      buddy.mouseSeen = true;
    }
    buddy.lastMoveAt = performance.now();
    const r = stageCanvas.getBoundingClientRect();
    stage.lookTarget = Math.max(-0.46, Math.min(0.46, (e.clientX - (r.left + r.width * 0.5)) / 560));
  }, { passive: true });

  window.addEventListener('mousedown', (e) => {
    if (!state.buddyOn || !buddy.body) return;
    if (e.target && e.target.closest && e.target.closest('button, a')) return;
    if (Math.hypot(e.clientX - buddy.x, e.clientY - buddy.y) < 170) {
      const c = buddy.body.clips.slash ? 'slash' : (buddy.body.clips.tap_l ? 'tap_l' : 'purr');
      buddy.mode = 'action';
      buddy.clip = c;
      buddy.t = 0;
      buddy.actionLeft = buddy.body.clips[c].seconds;
    }
  }, { passive: true });

  // Switch loop clip while preserving stride phase (no foot pop!)
  function setBuddyClip(want, preservePhase) {
    if (buddy.clip === want) return;
    const oldC = buddy.body.clips[buddy.clip];
    const newC = buddy.body.clips[want];
    if (preservePhase && oldC && newC && oldC.frames > 0) {
      buddy.t = (buddy.t / oldC.frames) * newC.frames;
    } else {
      buddy.t = 0;
    }
    buddy.clip = want;
  }

  // Smooth exponential dt filter (same technique as Overlay.cs for silky 144Hz motion!)
  let lastTs = performance.now();
  let smoothDt = 1 / 60;

  function frame(now) {
    const rawDt = Math.min(0.05, Math.max(0.001, (now - lastTs) / 1000));
    lastTs = now;
    smoothDt += (rawDt - smoothDt) * (Math.abs(rawDt - smoothDt) < 0.35 * smoothDt ? 0.1 : 0.5);
    const dt = smoothDt;

    const meta = activeRenderMeta();
    const coat = activeCoat(meta);
    const dittoFace = state.selectedId === 'ditto' && state.dittoFormId !== 'ditto';

    // 1. Hero Stage (full resolution, crisp 3x AA)
    if (stage.body && stage.motion && !state.catTributeOpen) {
      if (stage.actionLeft > 0) {
        stage.actionLeft -= dt;
        if (stage.actionLeft <= 0) { stage.clip = 'idle'; stage.t = 0; }
      }
      const c = stage.body.clips[stage.clip] || stage.body.clips.idle;
      stage.t += dt * c.fps;
      if (c.loop) stage.t %= c.frames;
      else stage.t = Math.min(stage.t, c.frames - 1);

      springStep(stage.angle, stage.aim, 11, dt);
      stage.motion.step(dt, c.name, stage.t, stage.angle.x, stage.angle.v, stage.lookTarget);

      const scaleFit = Math.min(stageCssW / 540, stageCssH / 460);
      const unit = (meta.stageScale || 152) * Math.max(0.65, Math.min(1.22, scaleFit)) * dpr;
      stageVP.draw(stage.body, stage.motion.pose, stage.angle.x, coat, unit, state.shading, dittoFace, 0.05);
    }

    // 2. Live Web Cursor Buddy (desktop-app smoothness, hysteresis, phase-matched strides)
    if (state.buddyOn && buddy.body && buddy.motion && buddy.mouseSeen) {
      const tx = buddy.mouseX + 54;
      const ty = buddy.mouseY + 46;
      const dx = tx - buddy.x, dy = ty - buddy.y;
      const dist = Math.hypot(dx, dy);

      if (buddy.mode === 'action') {
        buddy.actionLeft -= dt;
        buddy.vx *= Math.pow(0.01, dt);
        buddy.vy *= Math.pow(0.01, dt);
        if (buddy.actionLeft <= 0) { buddy.mode = 'idle'; setBuddyClip('idle', false); }
      } else {
        // Hysteresis prevents rapid flickering between idle / walk / run!
        if (buddy.mode === 'run') {
          if (dist < 42) buddy.mode = 'idle';
          else if (dist < 105) buddy.mode = 'walk';
        } else if (buddy.mode === 'walk') {
          if (dist > 185) buddy.mode = 'run';
          else if (dist < 24) buddy.mode = 'idle';
        } else {
          if (dist > 165) buddy.mode = 'run';
          else if (dist > 46) buddy.mode = 'walk';
        }

        if (buddy.mode === 'walk' || buddy.mode === 'run') {
          const maxSpd = buddy.mode === 'run' ? 460 : 210;
          const desiredSpd = Math.min(maxSpd, dist * 3.8);
          const ux = dx / Math.max(dist, 0.001), uy = dy / Math.max(dist, 0.001);
          const k = 1 - Math.exp(-10 * dt);
          buddy.vx += (ux * desiredSpd - buddy.vx) * k;
          buddy.vy += (uy * desiredSpd - buddy.vy) * k;
          buddy.x += buddy.vx * dt;
          buddy.y += buddy.vy * dt;

          const spd = Math.hypot(buddy.vx, buddy.vy);
          if (spd > 15) {
            const desiredAngle = Math.atan2(buddy.vx, buddy.vy);
            buddy.aim = buddy.angle.x + WRAP(desiredAngle - buddy.angle.x);
          }
          setBuddyClip(buddy.mode, true);
        } else {
          const damp = Math.exp(-12 * dt);
          buddy.vx *= damp; buddy.vy *= damp;
          buddy.x += buddy.vx * dt; buddy.y += buddy.vy * dt;

          const idleSec = (now - buddy.lastMoveAt) / 1000;
          if (buddy.mode === 'idle' && idleSec > 5.0 && buddy.body.clips.sit && buddy.body.clips.sit_loop) {
            buddy.mode = 'sit';
            setBuddyClip('sit', false);
          } else if (buddy.mode === 'sit') {
            const sc = buddy.body.clips.sit;
            if (buddy.t >= sc.frames - 1) {
              buddy.mode = 'sit_loop';
              setBuddyClip('sit_loop', false);
            }
          } else if (buddy.mode === 'idle') {
            setBuddyClip('idle', false);
          }
          buddy.aim = buddy.angle.x + WRAP(-0.18 - buddy.angle.x);
        }
      }

      const bc = buddy.body.clips[buddy.clip] || buddy.body.clips.idle;
      const spd = Math.hypot(buddy.vx, buddy.vy);
      const strideRate = buddy.clip === 'run' ? Math.max(0.85, Math.min(1.5, spd / 310))
        : buddy.clip === 'walk' ? Math.max(0.75, Math.min(1.35, spd / 150)) : 1;
      buddy.t += dt * bc.fps * strideRate;
      if (bc.loop) buddy.t %= bc.frames;
      else buddy.t = Math.min(buddy.t, bc.frames - 1);

      springStep(buddy.angle, buddy.aim, 10, dt);
      buddy.motion.step(dt, bc.name, buddy.t, buddy.angle.x, buddy.angle.v, 0);

      // Crisp desktop-scale buddy (72 art units = ~84px standing height, matching desktop app!)
      buddyVP.draw(buddy.body, buddy.motion.pose, buddy.angle.x, coat, 70 * dpr, state.shading, dittoFace, 0.04);
      buddyCanvas.style.transform = `translate3d(${(buddy.x - 130).toFixed(2)}px, ${(buddy.y - 160).toFixed(2)}px, 0)`;
    }

    requestAnimationFrame(frame);
  }

  updateHud();
  syncBodies();
  requestAnimationFrame(frame);
})();
