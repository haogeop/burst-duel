console.log('爆裂高手横屏战斗原型启动');

var systemInfo = tt.getSystemInfoSync();
var canvas = tt.createCanvas();
var ctx = canvas.getContext('2d');

var W = 0;
var H = 0;
var lastTime = 0;
var gravity = 980;

var state = {
  phase: 'aim',
  turn: 'player',
  message: '拖拽屏幕蓄力，松手发射',
  aiming: false,
  aimStart: null,
  aimVector: { x: 0, y: 0 },
  projectile: null,
  impactText: null,
};

var player = createCombatant('player', '侠客', 0.18, '#d9472f', '#ffe3a3');
var enemy = createCombatant('enemy', '机关师', 0.82, '#287d86', '#d9fff0');

function createCombatant(id, name, xRatio, armor, accent) {
  return {
    id: id,
    name: name,
    xRatio: xRatio,
    x: 0,
    y: 0,
    hp: 100,
    maxHp: 100,
    armor: armor,
    accent: accent,
  };
}

function layout() {
  systemInfo = tt.getSystemInfoSync();
  W = systemInfo.windowWidth;
  H = systemInfo.windowHeight;
  canvas.width = W;
  canvas.height = H;
  gravity = H * 1.65;

  player.x = W * player.xRatio;
  enemy.x = W * enemy.xRatio;
  player.y = H * 0.72;
  enemy.y = H * 0.72;
}

function launchPoint(combatant) {
  return {
    x: combatant.x,
    y: combatant.y - H * 0.18,
  };
}

function clamp(value, min, max) {
  return Math.max(min, Math.min(max, value));
}

function length(vec) {
  return Math.sqrt(vec.x * vec.x + vec.y * vec.y);
}

function normalize(vec) {
  var len = length(vec);
  if (len <= 0.001) return { x: 0, y: 0 };
  return { x: vec.x / len, y: vec.y / len };
}

function getTouch(event) {
  var touch = event.touches && event.touches[0];
  if (!touch && event.changedTouches) touch = event.changedTouches[0];
  if (!touch) return null;
  return { x: touch.clientX, y: touch.clientY };
}

function beginAim(event) {
  if (state.turn !== 'player' || state.projectile || player.hp <= 0 || enemy.hp <= 0) return;

  var touch = getTouch(event);
  if (!touch) return;

  state.aiming = true;
  state.aimStart = touch;
  state.aimVector = { x: 0, y: 0 };
  state.message = '调整角度和力度';
}

function updateAim(event) {
  if (!state.aiming || !state.aimStart) return;

  var touch = getTouch(event);
  if (!touch) return;

  var raw = {
    x: state.aimStart.x - touch.x,
    y: state.aimStart.y - touch.y,
  };
  var maxDrag = Math.min(W, H) * 0.28;
  var mag = clamp(length(raw), 0, maxDrag);
  var dir = normalize(raw);

  state.aimVector = {
    x: dir.x * mag,
    y: dir.y * mag,
  };
}

function releaseAim(event) {
  updateAim(event);

  if (!state.aiming) return;
  state.aiming = false;

  var power = length(state.aimVector);
  if (power < Math.min(W, H) * 0.03) {
    state.message = '拖拽距离太短，再试一次';
    return;
  }

  var dir = normalize(state.aimVector);
  var speed = clamp(power * 6.2, H * 1.0, H * 2.35);
  fireProjectile(player, {
    x: Math.abs(dir.x) * speed,
    y: dir.y * speed,
  });
}

function fireProjectile(owner, velocity) {
  var start = launchPoint(owner);
  state.projectile = {
    owner: owner.id,
    x: start.x,
    y: start.y,
    vx: velocity.x,
    vy: velocity.y,
    life: 0,
  };
  state.phase = 'flying';
  state.message = owner.id === 'player' ? '飞剑出手' : '敌方回合';
}

function aiTurn() {
  if (enemy.hp <= 0 || player.hp <= 0) return;

  var dx = player.x - enemy.x;
  var dy = (player.y - H * 0.18) - (enemy.y - H * 0.18);
  var flightTime = clamp(Math.abs(dx) / (W * 0.72), 0.82, 1.18);
  var vx = dx / flightTime;
  var vy = (dy - 0.5 * gravity * flightTime * flightTime) / flightTime;

  fireProjectile(enemy, { x: vx, y: vy });
}

function update(dt) {
  if (state.projectile) {
    var p = state.projectile;
    p.life += dt;
    p.vy += gravity * dt;
    p.x += p.vx * dt;
    p.y += p.vy * dt;

    var target = p.owner === 'player' ? enemy : player;
    var hit = hitTest(target, p.x, p.y);

    if (hit) {
      applyDamage(target, hit);
      state.projectile = null;
      endTurn();
      return;
    }

    if (p.y > H * 0.86 || p.x < -80 || p.x > W + 80 || p.life > 4.5) {
      state.projectile = null;
      state.message = '没有命中';
      endTurn();
    }
  }

  if (state.impactText) {
    state.impactText.life -= dt;
    state.impactText.y -= dt * 24;
    if (state.impactText.life <= 0) state.impactText = null;
  }
}

function hitTest(target, x, y) {
  var width = W * 0.075;
  var top = target.y - H * 0.31;
  var bottom = target.y - H * 0.02;
  var left = target.x - width;
  var right = target.x + width;

  if (x < left || x > right || y < top || y > bottom) return null;

  if (y < target.y - H * 0.23) return { zone: '头部', multiplier: 1.6, damage: 32 };
  if (y > target.y - H * 0.09) return { zone: '腿部', multiplier: 0.8, damage: 16 };
  return { zone: '身体', multiplier: 1.0, damage: 22 };
}

function applyDamage(target, hit) {
  var damage = Math.round(hit.damage * hit.multiplier);
  target.hp = Math.max(0, target.hp - damage);
  state.message = hit.zone + '命中，造成 ' + damage + ' 点伤害';
  state.impactText = {
    text: '-' + damage,
    x: target.x,
    y: target.y - H * 0.28,
    life: 0.8,
  };

  if (target.hp <= 0) {
    state.message = target.id === 'enemy' ? '胜利：击败敌方小队' : '失败：本轮败北';
    state.phase = 'finished';
  }
}

function endTurn() {
  if (player.hp <= 0 || enemy.hp <= 0) return;

  if (state.turn === 'player') {
    state.turn = 'enemy';
    state.phase = 'wait';
    setTimeout(aiTurn, 750);
  } else {
    state.turn = 'player';
    state.phase = 'aim';
    state.message = '拖拽屏幕蓄力，松手发射';
  }
}

function draw() {
  drawBackground();
  drawHud();
  drawArena();
  drawCombatant(player, 1);
  drawCombatant(enemy, -1);
  drawAimPreview();
  drawProjectile();
  drawImpactText();
  drawFooter();
}

function drawBackground() {
  var bg = ctx.createLinearGradient(0, 0, W, H);
  bg.addColorStop(0, '#10233b');
  bg.addColorStop(0.5, '#1f6b73');
  bg.addColorStop(1, '#632536');
  ctx.fillStyle = bg;
  ctx.fillRect(0, 0, W, H);

  ctx.fillStyle = 'rgba(255, 222, 132, 0.16)';
  ctx.beginPath();
  ctx.arc(W * 0.5, H * 0.47, H * 0.42, 0, Math.PI * 2);
  ctx.fill();

  drawMountain(W * 0.0, H * 0.62, '#12243a', 0.82);
  drawMountain(W * 0.0, H * 0.70, '#081725', 0.88);

  ctx.fillStyle = 'rgba(232, 255, 242, 0.18)';
  drawCloud(W * 0.13, H * 0.18, W * 0.18);
  drawCloud(W * 0.75, H * 0.16, W * 0.22);
}

function drawMountain(x, y, color, alpha) {
  ctx.save();
  ctx.globalAlpha = alpha;
  ctx.fillStyle = color;
  ctx.beginPath();
  ctx.moveTo(x, H);
  ctx.lineTo(x, y);
  ctx.bezierCurveTo(W * 0.16, y - H * 0.14, W * 0.24, y + H * 0.02, W * 0.36, y - H * 0.11);
  ctx.bezierCurveTo(W * 0.52, y - H * 0.28, W * 0.62, y + H * 0.04, W * 0.78, y - H * 0.12);
  ctx.bezierCurveTo(W * 0.88, y - H * 0.22, W * 0.96, y - H * 0.06, W, y - H * 0.18);
  ctx.lineTo(W, H);
  ctx.closePath();
  ctx.fill();
  ctx.restore();
}

function drawCloud(x, y, width) {
  ctx.beginPath();
  ctx.ellipse(x, y, width * 0.45, width * 0.09, 0, 0, Math.PI * 2);
  ctx.ellipse(x + width * 0.2, y - width * 0.03, width * 0.35, width * 0.08, 0, 0, Math.PI * 2);
  ctx.fill();
}

function drawHud() {
  drawHealthPanel(player, W * 0.03, H * 0.06, false);
  drawHealthPanel(enemy, W * 0.67, H * 0.06, true);

  ctx.fillStyle = 'rgba(8, 17, 28, 0.52)';
  roundRect(W * 0.38, H * 0.035, W * 0.24, H * 0.11, 14);
  ctx.fill();
  ctx.fillStyle = '#ffe6a4';
  ctx.font = boldFont(H * 0.045);
  ctx.textAlign = 'center';
  ctx.fillText('爆裂高手', W * 0.5, H * 0.083);
  ctx.font = font(H * 0.024);
  ctx.fillStyle = 'rgba(255,255,255,0.82)';
  ctx.fillText(state.turn === 'player' ? '玩家回合' : '敌方回合', W * 0.5, H * 0.125);
}

function drawHealthPanel(combatant, x, y, flip) {
  var panelW = W * 0.3;
  var panelH = H * 0.115;

  ctx.fillStyle = 'rgba(5, 15, 25, 0.58)';
  roundRect(x, y, panelW, panelH, 14);
  ctx.fill();

  ctx.fillStyle = '#fff0b8';
  ctx.font = boldFont(H * 0.032);
  ctx.textAlign = flip ? 'right' : 'left';
  ctx.fillText(combatant.name, flip ? x + panelW - 18 : x + 18, y + H * 0.043);

  var barX = x + 18;
  var barY = y + H * 0.065;
  var barW = panelW - 36;
  var barH = H * 0.025;

  ctx.fillStyle = 'rgba(0,0,0,0.36)';
  roundRect(barX, barY, barW, barH, barH * 0.5);
  ctx.fill();

  ctx.fillStyle = combatant.hp > 35 ? '#39d48b' : '#ffb443';
  roundRect(barX, barY, barW * (combatant.hp / combatant.maxHp), barH, barH * 0.5);
  ctx.fill();

  drawTeamSlots(x + (flip ? panelW - 18 - H * 0.035 * 5 : 18), y + H * 0.015, flip);
}

function drawTeamSlots(x, y, flip) {
  var radius = H * 0.018;
  for (var i = 0; i < 3; i++) {
    ctx.fillStyle = i === 0 ? '#ffe081' : 'rgba(255,255,255,0.25)';
    ctx.beginPath();
    ctx.arc(x + (flip ? -i : i) * radius * 2.4, y, radius, 0, Math.PI * 2);
    ctx.fill();
  }
}

function drawArena() {
  ctx.fillStyle = 'rgba(5, 13, 22, 0.64)';
  ctx.beginPath();
  ctx.ellipse(W * 0.5, H * 0.84, W * 0.42, H * 0.075, 0, 0, Math.PI * 2);
  ctx.fill();

  ctx.strokeStyle = 'rgba(255, 221, 128, 0.82)';
  ctx.lineWidth = Math.max(3, H * 0.01);
  ctx.beginPath();
  ctx.ellipse(W * 0.5, H * 0.815, W * 0.36, H * 0.045, 0, 0.04, Math.PI - 0.04);
  ctx.stroke();
}

function drawCombatant(combatant, facing) {
  var x = combatant.x;
  var y = combatant.y;
  var scale = H / 460;

  ctx.save();
  ctx.translate(x, y);
  ctx.scale(facing * scale, scale);

  ctx.fillStyle = 'rgba(0,0,0,0.28)';
  ctx.beginPath();
  ctx.ellipse(0, 8, 48, 13, 0, 0, Math.PI * 2);
  ctx.fill();

  ctx.fillStyle = combatant.armor;
  roundRect(-34, -110, 68, 102, 22);
  ctx.fill();

  ctx.fillStyle = combatant.accent;
  ctx.beginPath();
  ctx.arc(0, -136, 27, 0, Math.PI * 2);
  ctx.fill();

  ctx.fillStyle = '#241521';
  ctx.beginPath();
  ctx.arc(0, -153, 32, Math.PI, Math.PI * 2);
  ctx.fill();

  ctx.strokeStyle = '#ffe081';
  ctx.lineWidth = 8;
  ctx.lineCap = 'round';
  ctx.beginPath();
  ctx.moveTo(-24, -82);
  ctx.quadraticCurveTo(0, -64, 24, -82);
  ctx.stroke();

  ctx.strokeStyle = '#311927';
  ctx.lineWidth = 13;
  ctx.beginPath();
  ctx.moveTo(28, -86);
  ctx.lineTo(58, -48);
  ctx.stroke();
  ctx.beginPath();
  ctx.moveTo(-28, -86);
  ctx.lineTo(-55, -47);
  ctx.stroke();

  ctx.strokeStyle = combatant.accent;
  ctx.lineWidth = 7;
  ctx.beginPath();
  ctx.moveTo(-42, -18);
  ctx.quadraticCurveTo(0, -2, 42, -18);
  ctx.stroke();

  ctx.restore();
}

function drawAimPreview() {
  if (!state.aiming || state.turn !== 'player') return;

  var start = launchPoint(player);
  var dir = normalize(state.aimVector);
  var power = length(state.aimVector);
  var speed = clamp(power * 6.2, H * 1.0, H * 2.35);
  var velocity = {
    x: Math.abs(dir.x) * speed,
    y: dir.y * speed,
  };

  ctx.strokeStyle = 'rgba(255, 240, 166, 0.55)';
  ctx.lineWidth = Math.max(2, H * 0.006);
  ctx.setLineDash([8, 8]);
  ctx.beginPath();
  for (var i = 0; i < 24; i++) {
    var t = i * 0.075;
    var px = start.x + velocity.x * t;
    var py = start.y + velocity.y * t + 0.5 * gravity * t * t;
    if (i === 0) ctx.moveTo(px, py);
    else ctx.lineTo(px, py);
  }
  ctx.stroke();
  ctx.setLineDash([]);

  ctx.strokeStyle = '#ffdf74';
  ctx.lineWidth = Math.max(4, H * 0.012);
  ctx.beginPath();
  ctx.moveTo(start.x, start.y);
  ctx.lineTo(start.x + dir.x * Math.min(power, H * 0.22), start.y + dir.y * Math.min(power, H * 0.22));
  ctx.stroke();
}

function drawProjectile() {
  if (!state.projectile) return;

  var p = state.projectile;
  ctx.save();
  ctx.translate(p.x, p.y);
  var angle = Math.atan2(p.vy, p.vx);
  ctx.rotate(angle);

  var glow = ctx.createRadialGradient(0, 0, 2, 0, 0, H * 0.05);
  glow.addColorStop(0, '#fff2a8');
  glow.addColorStop(1, 'rgba(255, 122, 42, 0)');
  ctx.fillStyle = glow;
  ctx.beginPath();
  ctx.arc(0, 0, H * 0.06, 0, Math.PI * 2);
  ctx.fill();

  ctx.strokeStyle = '#fff1a0';
  ctx.lineWidth = H * 0.014;
  ctx.lineCap = 'round';
  ctx.beginPath();
  ctx.moveTo(-H * 0.055, 0);
  ctx.lineTo(H * 0.035, 0);
  ctx.stroke();

  ctx.fillStyle = '#ff5530';
  ctx.beginPath();
  ctx.moveTo(H * 0.045, 0);
  ctx.lineTo(H * 0.012, -H * 0.018);
  ctx.lineTo(H * 0.012, H * 0.018);
  ctx.closePath();
  ctx.fill();

  ctx.restore();
}

function drawImpactText() {
  if (!state.impactText) return;

  ctx.save();
  ctx.globalAlpha = clamp(state.impactText.life / 0.8, 0, 1);
  ctx.fillStyle = '#fff2a8';
  ctx.strokeStyle = '#7d251d';
  ctx.lineWidth = 4;
  ctx.font = boldFont(H * 0.06);
  ctx.textAlign = 'center';
  ctx.strokeText(state.impactText.text, state.impactText.x, state.impactText.y);
  ctx.fillText(state.impactText.text, state.impactText.x, state.impactText.y);
  ctx.restore();
}

function drawFooter() {
  ctx.fillStyle = 'rgba(6, 15, 24, 0.52)';
  roundRect(W * 0.24, H * 0.9, W * 0.52, H * 0.065, 16);
  ctx.fill();
  ctx.fillStyle = '#fff0b8';
  ctx.font = font(H * 0.03);
  ctx.textAlign = 'center';
  ctx.fillText(state.message, W * 0.5, H * 0.942);
}

function roundRect(x, y, w, h, r) {
  var radius = Math.min(r, w * 0.5, h * 0.5);
  ctx.beginPath();
  ctx.moveTo(x + radius, y);
  ctx.lineTo(x + w - radius, y);
  ctx.quadraticCurveTo(x + w, y, x + w, y + radius);
  ctx.lineTo(x + w, y + h - radius);
  ctx.quadraticCurveTo(x + w, y + h, x + w - radius, y + h);
  ctx.lineTo(x + radius, y + h);
  ctx.quadraticCurveTo(x, y + h, x, y + h - radius);
  ctx.lineTo(x, y + radius);
  ctx.quadraticCurveTo(x, y, x + radius, y);
  ctx.closePath();
}

function font(size) {
  return Math.round(size) + 'px Arial, sans-serif';
}

function boldFont(size) {
  return 'bold ' + Math.round(size) + 'px Arial, sans-serif';
}

function loop(timestamp) {
  if (!lastTime) lastTime = timestamp;
  var dt = Math.min((timestamp - lastTime) / 1000, 0.033);
  lastTime = timestamp;

  update(dt);
  draw();
  requestAnimationFrame(loop);
}

layout();
tt.onTouchStart(beginAim);
tt.onTouchMove(updateAim);
tt.onTouchEnd(releaseAim);
tt.onTouchCancel(function() {
  state.aiming = false;
});
tt.onShow(function() {
  layout();
});
tt.onMemoryWarning(function() {
  console.warn('memory warning: prototype has no large resources yet');
});
requestAnimationFrame(loop);
