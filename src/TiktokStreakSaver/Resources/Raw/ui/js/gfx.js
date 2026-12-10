/* Screen transitions picked in the round-2 questionnaire:
   portal (3, 4)   a plasma circle opens out of the tapped tab (purple) or out of the bottom (fire),
   slide  (9)      screens slide in layers with a light sweep, used for a chat and back,
   intro  (16)     the first screen rises out of a warm dark with floating embers.
   One WebGL canvas, shown only while a transition runs. DOM elements animate only transform and opacity. */
window.GFX = (() => {
  const isPhone = () => innerWidth < 960;
  const hex = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16) / 255);

  /* ---------- easing helpers ---------- */
  const ss = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
  const eo = x => { x = Math.min(1, Math.max(0, x)); return 1 - (1 - x) ** 3; };
  const ei = x => { x = Math.min(1, Math.max(0, x)); return x * x * x; };
  const when = (fn, v) => { for (let p = 0; p <= 1; p += .002) if (fn(p) >= v) return p; return 1; };
  const LIN = CSS.supports('animation-timing-function', 'linear(0, 1)');
  function spring(k, c) {
    let x = 0, v = 0, t = 0; const dt = 1 / 240, pts = [0];
    while (t < 2.5) { const a = -k * (x - 1) - c * v; v += a * dt; x += v * dt; t += dt; pts.push(x); if (t > .25 && Math.abs(x - 1) < .0015 && Math.abs(v) < .02) break; }
    const n = 48, out = []; for (let i = 0; i <= n; i++) out.push(+pts[Math.round(i / n * (pts.length - 1))].toFixed(4));
    out[n] = 1;
    return { ease: LIN ? `linear(${out.join(',')})` : 'cubic-bezier(.2,1.25,.35,1)', dur: Math.round(t * 1000) };
  }
  const SP = { soft: spring(190, 21), pop: spring(300, 19) };

  /* ---------- WebGL ---------- */
  const VS = 'attribute vec2 p;void main(){gl_Position=vec4(p,0.,1.);}';
  const FS = oct => `#ifdef GL_FRAGMENT_PRECISION_HIGH
precision highp float;
#else
precision mediump float;
#endif
uniform vec2 uRes,uO;uniform float uP,uT,uM,uK;uniform vec3 uC1,uC2,uC3;
float hs(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
float vn(vec2 p){vec2 i=floor(p),f=fract(p);vec2 u=f*f*(3.-2.*f);return mix(mix(hs(i),hs(i+vec2(1.,0.)),u.x),mix(hs(i+vec2(0.,1.)),hs(i+vec2(1.,1.)),u.x),u.y);}
float fbm(vec2 p){float v=0.,a=.5;for(int i=0;i<${oct};i++){v+=a*vn(p);p=p*2.02+vec2(3.1,1.7);a*=.5;}return v;}
float eo(float x){x=clamp(x,0.,1.);return 1.-pow(1.-x,3.);}
float ei(float x){x=clamp(x,0.,1.);return x*x*x;}
vec4 portal(vec2 uv){
 vec2 d=(uv-uO)*vec2(uRes.x/uRes.y,1.);float r=length(d),an=atan(d.y,d.x);
 float w=(fbm(vec2(an*1.7+3.,r*2.4-uT*1.4))-.5)*.16;
 float R1=-.05+1.35*eo(smoothstep(0.,.55,uP)),R2=-.05+1.35*ei(smoothstep(.48,1.,uP));
 float dO=R1+w-r,dI=r-(R2+w*.7);
 float ins=smoothstep(0.,.01,dO)*smoothstep(0.,.01,dI);
 float a2=an+r*3.2-uT*1.3;vec2 sw=vec2(cos(a2),sin(a2))*r*3.;
 float pl=fbm(sw+fbm(sw*1.3+uT*.3)*1.6);
 vec3 c=mix(uC1*.55,uC2,smoothstep(.35,.78,pl))+uC3*pow(pl,6.)*3.2;
 c*=1.-.35*smoothstep(0.,1.3,r);
 float rim=exp(-abs(dO)*55.)+exp(-abs(dI)*55.)*step(.48,uP);
 float spill=exp(-max(-dO,0.)*10.)*(1.-ins)*.3*(1.-step(.55,uP));
 return vec4(c*ins+uC3*rim*1.2+uC2*spill,clamp(ins+rim*.85+spill*.5,0.,1.));}
vec4 wash(vec2 uv){
 float x=uK>0.?uv.x:1.-uv.x,fr=-.4+1.8*uP,s=sin(3.14159*uP);
 float g=exp(-pow((x-fr)*2.6,2.))*s,st=.75+.25*vn(vec2(uv.y*14.,uT*3.));
 return vec4(uC1*g*.5*st+uC3*exp(-pow((x-fr)*12.,2.))*s*.25,g*.22);}
vec4 breath(vec2 uv){
 float s=sin(3.14159*clamp(uP,0.,1.)),cov=pow(s,.8)*.94,g=exp(-uv.y*3.)*(.6+.4*sin(uT*5.))*s;
 float n=fbm(uv*vec2(3.,5.)+vec2(0.,-uT*.6));
 return vec4(vec3(.03,.01,.02)*cov+uC1*g*.7*(.6+.6*n)+uC2*pow(n,4.)*g,clamp(cov+g*.3,0.,1.));}
void main(){
 vec2 uv=gl_FragCoord.xy/uRes;
 gl_FragColor=uM<.5?portal(uv):uM<1.5?wash(uv):breath(uv);}`;
  const PVS = 'attribute vec4 a;attribute vec3 c;uniform float uS;uniform vec2 uV;varying vec4 v;void main(){gl_Position=vec4(a.x/uV.x*2.-1.,1.-a.y/uV.y*2.,0.,1.);gl_PointSize=a.z*uS;v=vec4(c*a.w,a.w);}';
  const PFS = 'precision mediump float;varying vec4 v;void main(){vec2 q=gl_PointCoord-.5;float d=dot(q,q)*4.;float core=exp(-d*12.),halo=exp(-d*2.6)*.5;gl_FragColor=vec4(v.rgb*(core+halo)+v.a*core*.45,0.)*step(d,1.);}';

  let cv, gl, P1, P2, U, uS, uV, aP, aA, aC, quad, pbuf, ok = null, Q = 1;
  function prog(vs, fs) {
    const p = gl.createProgram();
    for (const [t, s] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
      const sh = gl.createShader(t); gl.shaderSource(sh, s); gl.compileShader(sh);
      if (!gl.getShaderParameter(sh, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(sh));
      gl.attachShader(p, sh);
    }
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p));
    return p;
  }
  function init() {
    if (ok !== null) return ok;
    try {
      cv = document.createElement('canvas'); cv.id = 'gfx'; cv.hidden = true; cv.setAttribute('aria-hidden', 'true');
      gl = cv.getContext('webgl', { premultipliedAlpha: true, alpha: true, antialias: false, depth: false, stencil: false });
      if (!gl) return ok = false;
      P1 = prog(VS, FS(isPhone() ? 4 : 5)); P2 = prog(PVS, PFS);
      quad = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, quad); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
      U = {}; ['uRes', 'uO', 'uP', 'uT', 'uM', 'uK', 'uC1', 'uC2', 'uC3'].forEach(n => U[n] = gl.getUniformLocation(P1, n));
      uS = gl.getUniformLocation(P2, 'uS'); uV = gl.getUniformLocation(P2, 'uV');
      aP = gl.getAttribLocation(P1, 'p'); aA = gl.getAttribLocation(P2, 'a'); aC = gl.getAttribLocation(P2, 'c');
      pbuf = gl.createBuffer();
      cv.addEventListener('webglcontextlost', e => { e.preventDefault(); ok = false; stop(); });
      document.body.appendChild(cv);
      return ok = true;
    } catch (e) { console.warn('gfx', e); return ok = false; }
  }
  function size() {
    // the effects are soft, so a phone draws them at well under screen resolution
    Q = isPhone() ? .65 : Math.min(1.5, (devicePixelRatio || 1) * .75);
    const w = Math.round(innerWidth * Q), h = Math.round(innerHeight * Q);
    if (cv.width !== w || cv.height !== h) { cv.width = w; cv.height = h; }
  }

  /* ---------- particles: simulated here, drawn as glowing points ---------- */
  const MAX = 1500, PT = { n: 0 }, KEYS = ['x', 'y', 'vx', 'vy', 'age', 'life', 'sz', 'r', 'g', 'b'];
  KEYS.forEach(k => PT[k] = new Float32Array(MAX));
  const pdata = new Float32Array(MAX * 7);
  function emit(x, y, vx, vy, life, sz, col) {
    if (PT.n >= MAX) return; const i = PT.n++;
    PT.x[i] = x; PT.y[i] = y; PT.vx[i] = vx; PT.vy[i] = vy; PT.age[i] = 0; PT.life[i] = life; PT.sz[i] = sz; [PT.r[i], PT.g[i], PT.b[i]] = col;
  }
  function step(dt, t) {
    let j = 0;
    for (let i = 0; i < PT.n; i++) {
      PT.age[i] += dt; if (PT.age[i] > PT.life[i]) continue;
      PT.vy[i] -= 60 * dt; PT.vx[i] += Math.sin(PT.y[i] * .035 + t * 2.3 + i) * 70 * dt;
      PT.x[i] += PT.vx[i] * dt; PT.y[i] += PT.vy[i] * dt;
      if (j !== i) for (const k of KEYS) PT[k][j] = PT[k][i];
      j++;
    }
    PT.n = j;
  }
  function draw(x, c, p, t) {
    gl.viewport(0, 0, cv.width, cv.height); gl.clearColor(0, 0, 0, 0); gl.clear(gl.COLOR_BUFFER_BIT); gl.enable(gl.BLEND);
    if (x && p < 1) {
      gl.useProgram(P1); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
      gl.bindBuffer(gl.ARRAY_BUFFER, quad); gl.enableVertexAttribArray(aP); gl.vertexAttribPointer(aP, 2, gl.FLOAT, false, 0, 0);
      gl.uniform2f(U.uRes, cv.width, cv.height); gl.uniform2f(U.uO, x.o.x / innerWidth, 1 - x.o.y / innerHeight);
      gl.uniform1f(U.uP, p); gl.uniform1f(U.uT, t); gl.uniform1f(U.uM, x.mode); gl.uniform1f(U.uK, x.k || 0);
      gl.uniform3fv(U.uC1, c[0]); gl.uniform3fv(U.uC2, c[1]); gl.uniform3fv(U.uC3, c[2]);
      gl.drawArrays(gl.TRIANGLES, 0, 3); gl.disableVertexAttribArray(aP);
    }
    if (PT.n) {
      for (let i = 0; i < PT.n; i++) {
        const f = PT.age[i] / PT.life[i], o = i * 7;
        pdata[o] = PT.x[i]; pdata[o + 1] = PT.y[i]; pdata[o + 2] = PT.sz[i] * (1 - .5 * f); pdata[o + 3] = Math.min(1, PT.age[i] * 10) * (1 - f) ** 1.3;
        pdata[o + 4] = PT.r[i]; pdata[o + 5] = PT.g[i]; pdata[o + 6] = PT.b[i];
      }
      gl.useProgram(P2); gl.blendFunc(gl.ONE, gl.ONE); gl.uniform1f(uS, Q * 2.2); gl.uniform2f(uV, innerWidth, innerHeight);
      gl.bindBuffer(gl.ARRAY_BUFFER, pbuf); gl.bufferData(gl.ARRAY_BUFFER, pdata.subarray(0, PT.n * 7), gl.DYNAMIC_DRAW);
      gl.enableVertexAttribArray(aA); gl.enableVertexAttribArray(aC);
      gl.vertexAttribPointer(aA, 4, gl.FLOAT, false, 28, 0); gl.vertexAttribPointer(aC, 3, gl.FLOAT, false, 28, 16);
      gl.drawArrays(gl.POINTS, 0, PT.n); gl.disableVertexAttribArray(aA); gl.disableVertexAttribArray(aC);
    }
  }

  /* one effect at a time; a new one cancels the one before */
  let run = 0;
  function play(x) {
    const my = ++run;
    if (!init()) return new Promise(res => setTimeout(() => res(my === run), x.d * (1 - (x.p0 || 0))));
    size(); PT.n = 0; cv.hidden = false;
    const c = x.c.map(hex), pal = (x.pal || x.c).map(hex), p0 = x.p0 || 0, span = x.d * (1 - p0);
    return new Promise(res => {
      const t0 = performance.now(); let last = t0;
      function fr(now) {
        if (my !== run) return res(false);
        const el = now - t0, p = Math.min(1, p0 + el / x.d), dt = Math.min(.05, (now - last) / 1000); last = now;
        if (x.emit && p < .85) {
          const n = Math.round(dt * 260 * Math.min(2.5, innerWidth / 300));
          for (let k = 0; k < n; k++) emit(Math.random() * innerWidth, innerHeight + 6, (Math.random() - .5) * 30, -(90 + Math.random() * 150), 1.1 + Math.random() * .9, 1.6 + Math.random() * 2.6, pal[(Math.random() * pal.length) | 0]);
        }
        step(dt, now / 1000);
        draw(x, c, p, 3 + el / 1000);
        if ((el < span || PT.n) && el < span + 2600) requestAnimationFrame(fr);
        else { stop(); res(true); }
      }
      requestAnimationFrame(fr);
    });
  }
  function stop() {
    run++; PT.n = 0;
    if (ok && gl) { gl.clearColor(0, 0, 0, 0); gl.clear(gl.COLOR_BUFFER_BIT); }
    if (cv) cv.hidden = true;
  }

  /* ---------- choreography: every block changes when the effect passes over it ---------- */
  const BLOCK = '.hd,.card,.search,.chips,.selbar,.list>*,.bub,.chatempty';
  function blocks(s) {
    if (!s) return [];
    const all = [...s.querySelectorAll(BLOCK)], set = new Set(all), H = innerHeight;
    return all.filter(e => { for (let p = e.parentElement; p && p !== s; p = p.parentElement) if (set.has(p)) return false; return true; })
      .map(e => [e, e.getBoundingClientRect()]).filter(([, r]) => r.bottom > -40 && r.top < H + 40 && r.width);
  }
  let anims = [];
  const A = (e, kf, o) => { const a = e.animate(kf, o); anims.push(a); return a; };
  const inn = (e, delay, from, sp) => A(e, [{ opacity: 0, transform: from }, { opacity: 1, transform: 'none' }], { duration: sp.dur, delay, easing: sp.ease, fill: 'backwards' });
  const out = (e, delay, to, dur, ez = 'cubic-bezier(.45,0,1,.6)') => A(e, [{ opacity: 1, transform: 'none' }, { opacity: 0, transform: to }], { duration: dur, delay, easing: ez, fill: 'both' });
  function settle() { anims.forEach(a => a.cancel()); anims = []; stop(); }

  /* kind: 'portal' | 'slide' | 'intro'. Returns a promise that resolves when the old screen can go. */
  function swap({ kind, from, to, o, c, d = 1050, dx = 40, onReveal }) {
    settle();
    const H = innerHeight, olds = blocks(from), news = blocks(to);
    const rad = r => Math.hypot((r.left + r.width / 2 - o.x) / H, (r.top + r.height / 2 - o.y) / H);
    if (kind === 'portal') {
      const R1 = p => -.05 + 1.35 * eo(ss(0, .55, p)), R2 = p => -.05 + 1.35 * ei(ss(.48, 1, p));
      olds.forEach(([e, r]) => out(e, when(R1, rad(r)) * d, 'scale(.93)', 180));
      news.forEach(([e, r]) => { const t = when(R2, rad(r) + .02) * d; inn(e, t, 'scale(.88)', SP.pop); onReveal && onReveal(e, t); });
      return play({ mode: 0, o, c, d });
    }
    if (kind === 'slide') {
      olds.forEach(([e], i) => A(e, [{ opacity: 1, transform: 'none' }, { opacity: 0, transform: `translateX(${(-dx * 2.25 * (i ? 1 : .5)).toFixed(1)}px) scale(.97)` }], { duration: 250, delay: Math.min(i, 8) * 14, easing: 'cubic-bezier(.5,0,.75,0)', fill: 'both' }));
      news.forEach(([e], i) => inn(e, 90 + Math.min(i, 8) * 24, `translateX(${(dx * 3.75 * (i ? 1 : .5)).toFixed(1)}px)`, SP.soft));
      return play({ mode: 1, o: { x: 0, y: 0 }, c: ['#7b3cff', '#fe2c55', '#ffffff'], d: 760, k: dx < 0 ? 1 : -1 });
    }
    // intro: start at the darkest moment of the breath and rise out of it
    news.forEach(([e], i) => { const t = 80 + Math.min(i, 10) * 40; inn(e, t, 'translateY(16px)', SP.soft); onReveal && onReveal(e, t); });
    return play({ mode: 2, o: { x: 0, y: 0 }, c: ['#ff5a1f', '#ffb13b', '#ffffff'], d: 1200, p0: .5, emit: 1 });
  }

  /* the tab marker stretches like a drop on the way and lands with a wobble (9) */
  function liquid(pill, a, b, rtl) {
    if (!pill || !pill.animate || a === b) return;
    const desk = !isPhone(), s = rtl && !desk ? -1 : 1;
    const T = n => desk ? `0 ${(n * 60).toFixed(1)}px` : `${(n * s * 100).toFixed(2)}% 0`;
    const m = (a + b) / 2, ov = (b - a) * .07;
    const S1 = desk ? '1.04 1.45' : '2.05 .74', S2 = desk ? '.98 .88' : '.86 1.14', S3 = desk ? '1 1.03' : '1.04 .97';
    pill.style.transition = 'none';
    pill.animate([{ translate: T(a), scale: '1 1' }, { translate: T(m), scale: S1, offset: .4 }, { translate: T(b + ov), scale: S2, offset: .7 }, { translate: T(b - ov * .3), scale: S3, offset: .86 }, { translate: T(b), scale: '1 1' }],
      { duration: 620, easing: 'cubic-bezier(.32,0,.18,1)' }).onfinish = () => { pill.style.transition = ''; };
  }
  /* a ring of light where the finger touched */
  function ripple(layer, x, y) {
    const r = document.createElement('i'); r.className = 'rip'; r.style.left = x + 'px'; r.style.top = y + 'px'; layer.appendChild(r);
    r.animate([{ transform: 'scale(.2)', opacity: .9 }, { transform: 'scale(2.6)', opacity: 0 }], { duration: 520, easing: 'cubic-bezier(.2,.7,.3,1)' }).onfinish = () => r.remove();
  }

  return { swap, settle, liquid, ripple, PURPLE: ['#2a0a5e', '#7b3cff', '#25f4ee'], FIRE: ['#3a0c10', '#ff5a1f', '#ffd27a'] };
})();
