#version 300 es
precision highp float;
/* 画好的：uFar 天、云、远处的地方（下沿就是地平线）；uVeil 哪里是云（r）、哪里是远处的房子和树（g）；uGate 她身后那道大尖拱（回廊、花园门、露台、藏书馆）；uLog 左边近处的摆设；uStar 嵌在地上的家徽罗盘星；uMoon 月亮 */
uniform sampler2D uNoise, uFar, uVeil, uGate, uLog, uStar, uMoon;
uniform vec2 uRes, uAnchor;
uniform vec3 uBase, uGold, uBack, uDisk, uLow;                // uBack：远景看向哪儿、多大
uniform vec4 uDisc, uAir;                                     // 日月的位置和大小；星星、光束、天亮了多少、天亮后还留多少流光
uniform vec4 uGateAt, uLogAt;                                 // 两层在屏幕的哪儿：左上角，一个像素是图的几分之几
uniform vec4 uGround, uNearBy;                                // 地面：海平线 (x, y)、她脚下的 y、镜头走近了多少倍；她那一层：锚点 x、对着的 x、放大多少、罗盘星亮不亮
uniform vec4 uLamp[3];                                        // 灯：位置、光有多大、多亮
uniform vec4 uFoot;                                           // 两层的底边在屏幕的哪一行；月亮用不用画的；勾金线的亮度
uniform float uRoom;                                          // 1 在屋里（藏书馆）：拱以外都是墙，再往上是暗的拱顶
uniform float uT, uStreak, uSwing;
uniform vec2 uHush;                                           // 字在左边还是上边：那一侧压暗一点，字才看得清
out vec4 o;
const float HOR = 1345., TOEX = 834.9, DEEP = 1800., RING = 620.;      // 地平线；她的脚尖；镜头离她多远；罗盘星的半径
float nz(vec2 p) { return texture(uNoise, p).r; }
/* 场景坐标 → 天空图坐标：图宽 4000、高 2025，下沿就是海平线 */
vec2 at(vec2 b) { float t = (HOR - b.y) / 2025.; return vec2((b.x + 1900.) / 4000., 1. - clamp(t > 1. ? 2. - t : t, .001, .999)); }      // 比图还高的地方翻回来接着用
/* 天亮是从日月那里一圈圈漫开的，先照亮近处，再到天边 */
float wakeAt(vec2 b) { return smoothstep(0., 1., uAir.z * 2.6 - length(b - uDisc.xy) / 1500.); }

/* 她身后的天。b 是远景坐标 */
vec3 sky(vec2 b, bool mirror) {
  float up = HOR - b.y, wake = wakeAt(b);
  vec2 e = b - uDisc.xy;
  float r = length(e);
  /* 高处的云慢慢飘、慢慢翻；远处的房子和树一动不动。遮挡图的蓝是“离房子多远”：挨着房子的天不挪，免得塔尖被带弯 */
  vec2 q = at(b), v = texture(uVeil, q).rg;
  float loose = smoothstep(200., 900., up) * texture(uVeil, q).b;
  if (loose > .004) { vec2 k = b + loose * (vec2(150. * sin(uT * .012) + uSwing * .5, 0.) + (vec2(nz(b * .0009 + uT * .0017), nz(b * .0009 + .5 - uT * .0014)) - .5) * vec2(46., 26.)); q = at(k); v.r = texture(uVeil, q).r; }
  vec3 day = texture(uFar, q).rgb;
  vec3 c = mix(uBase * (.50 + 1.15 * dot(day, vec3(.3, .5, .2))), day, wake);

  /* 日月：在云和城的后面 */
  float low = smoothstep(-20., 130., up), disc = smoothstep(uDisc.z + uDisc.w, uDisc.z - uDisc.w, r) * low, veil = max(v.r * .92, v.g);
  vec3 face = uDisk * (.86 + .14 * smoothstep(-uDisc.z, uDisc.z, -e.y));
  if (uFoot.z > .5) face = pow(texture(uMoon, .5 + e / (uDisc.z * 2.) * .925).rgb, vec3(1.12)) * uDisk * 1.12;
  c = mix(c, face, disc * wake * .97 * (1. - veil));
  c += uDisk * wake * (exp(-max(r - uDisc.z, 0.) / (uDisc.z * .55)) * .24 + exp(-r / 720.) * .17) * (1. - disc) * (1. - .45 * veil);
  c += uDisk * wake * exp(-r / 360.) * .20 * v.r;             // 日月前面的云会被照透一点

  /* 光束从日月往外铺 */
  if (uAir.y > 0. && !mirror && r < 2600. && wake > 0.) {
    float an = atan(e.y, e.x) / 6.2831853;
    float sh = nz(vec2(an, uT * .004)) * .6 + nz(vec2(an * 2. + .3, .5 - uT * .006)) * .4;
    c += uDisk * uAir.y * wake * smoothstep(.42, .85, sh) * smoothstep(uDisc.z * .6, uDisc.z * 1.6, r) * exp(-r / 900.) * .30 * (1. - .6 * veil);
  }
  return c;
}

/* 竖着的一层。天亮之前是暗的，边上勾着金线；天亮以后是画。at 见 uGateAt；big 是那道拱（左右出了图就翻过来接着），不然是近处的摆设 */
vec4 wall(sampler2D s, vec4 at, vec2 f, float wake, bool big) {
  vec2 u = (f - at.xy) * at.zw;
  if (u.y >= 1. || !big && (u.x <= 0. || u.x >= 1.)) return vec4(0.);
  if (big) { u.x = abs(u.x); u.x = 1. - abs(1. - u.x); }
  if (u.y <= 0.) return big && uRoom > .5 ? vec4(mix(uBase * .20, texture(s, vec2(u.x, .003)).rgb * .10, wake), 1.) : vec4(0.);      // 拱顶再往上，接着图最上面那一行暗下去
  vec4 p = texture(s, u);
  float top = big && uRoom > .5 ? smoothstep(0., .22, u.y) : 1.;
  if (p.a < .004) return p;
  if (wake > .995 && top > .999) return p;
  float l = dot(p.rgb, vec3(.3, .5, .2));
  vec3 dark = uBase * (.10 * p.a + 1.25 * l);
  if (uFoot.w > .003) {
    vec2 d = 1.4 / vec2(textureSize(s, 0));
    float x = dot(texture(s, u + vec2(d.x, 0.)) - texture(s, u - vec2(d.x, 0.)), vec4(.3, .5, .2, .5)), y = dot(texture(s, u + vec2(0., d.y)) - texture(s, u - vec2(0., d.y)), vec4(.3, .5, .2, .5));
    float run = .55 + .45 * sin(uT * 1.5 - f.y / uRes.y * 9. + u.x * 5.);
    dark += uGold * smoothstep(.07, .30, length(vec2(x, y))) * uFoot.w * (.35 + .65 * run * run) * p.a;
  }
  return vec4(mix(mix(uBase * .20 * p.a, dark, top), p.rgb * mix(.10, 1., top), wake), p.a);      // 拱顶越往上越暗，和图外面接得上
}

/* 脚下：漫着一层薄水的石板地。近处看得见石头和罗盘星，远处就是水；天、拱、摆设都倒在里面 */
vec3 ground(vec2 f, vec2 b, float wake) {
  float d = b.y - HOR, k = 1. / (d + 60.);
  float w = (nz(vec2(b.x * k * .16 + uT * .0016, log(d + 40.) * 1.10 - uT * .010)) - .5) + (nz(vec2(b.x * k * .52 - uT * .0024, log(d + 40.) * 2.90 + uT * .016 + .3)) - .5) * .6;
  float calm = smoothstep(0., 520., d);
  vec3 c = sky(vec2(b.x + w * d * .05, HOR - d * (1. + w * .16) - 2. - abs(w) * 10.), true);
  /* 竖着的东西照着自己的底边翻过来 */
  float g1 = f.y - uFoot.x, g2 = f.y - uFoot.y;
  if (g1 > 0.) { vec4 p = wall(uGate, uGateAt, vec2(f.x + w * (4. + g1 * .055), uFoot.x - g1 * (1. + w * .10) - abs(w) * 3.), wake, true); c = c * (1. - p.a) + p.rgb; }
  if (g2 > 0.) { vec4 p = wall(uLog, uLogAt, vec2(f.x + w * (4. + g2 * .055), uFoot.y - g2 * (1. + w * .10) - abs(w) * 3.), wake, false); c = c * (1. - p.a) + p.rgb; }
  c *= 1. + w * mix(.10, .34, calm);

  /* 换算成地面上的位置：脚尖是原点，x 往右，y 往远处 */
  float s = max((f.y - uGround.y) / (uGround.z - uGround.y), .0005), sr = 1. / (1. + (1. / s - 1.) / uGround.w);
  vec2 p = vec2(((f.x - uGround.x) / s + uGround.x - uNearBy.x) / uNearBy.z + uNearBy.y - TOEX, DEEP * (1. / sr - 1.));
  float stone = smoothstep(.30, .62, sr);
  vec3 deep = mix(uBase * 1.1, uLow * .16 + uBase * .5, uAir.z);
  float show = .10 + .42 * calm;
  if (stone > 0.) {
    /* 斜铺的深浅两色石板，边缘按一个像素多宽来匀，远处自己化开 */
    vec2 t = mat2(.7071, .7071, -.7071, .7071) * p / 430., fw = max(abs(dFdx(t)), abs(dFdy(t))) + .012, i = 2. * (abs(fract((t - .5 * fw) * .5) - .5) - abs(fract((t + .5 * fw) * .5) - .5)) / fw;
    float tile = .5 - .5 * i.x * i.y, vein = nz(p * .00070 + nz(p * .0011) * .25), grain = 1. - smoothstep(.0, .045, abs(vein - .52));
    deep = mix(deep, deep * mix(.62, 1.55, tile) + uLow * uAir.z * grain * .05, stone);
    /* 罗盘星：古金嵌的，水面一晃它也跟着轻轻晃 */
    vec2 m = p + w * vec2(7., 16.); float ring = length(m) / RING;
    if (ring < 1.) {
      /* 斜着看，竖向压得很扁：竖着多取几下，细的金线才不会糊没 */
      vec2 uv = .5 + vec2(m.x, -m.y) / (2. * RING) * .952, du = dFdx(uv), dv = dFdy(uv); vec3 g = vec3(0.);
      for (int n = 0; n < 7; n++) g += textureGrad(uStar, uv + dv * (float(n) - 3.) / 7., du, dv / 7.).rgb / 7.;
      float gm = clamp(max(g.r, g.g) * 1.55 - .10, 0., 1.) * smoothstep(1., .985, ring); g = min(g * 1.25, 1.);
      deep = mix(deep, deep * .55, smoothstep(1., .985, ring) * stone); show = mix(show, max(show, .60), smoothstep(1., .985, ring) * stone);
      vec3 lit = g * (uBase * 1.6 + (uLow * .55 + uDisk * .85) * uAir.z) * (1. + w * .7) + uGold * g * uNearBy.w * (.8 + .5 * sin(uT * 1.7 - ring * 6.));
      deep = mix(deep, lit, gm * stone); show = mix(show, .90, gm * stone);
    }
  }
  c = mix(c * vec3(.90, .93, .97), deep, show);
  /* 日月在水上拖出的一条碎光 */
  float path = (b.x - uDisc.x) / (uDisc.z * .42 + d * .30);
  c += uDisk * uAir.z * exp(-path * path) * smoothstep(.10, .34, w) * .50 * smoothstep(4., 40., d);
  /* 天和水相接的地方，一线亮 */
  c += uLow * uAir.z * exp(-d / 9.) * .22;
  for (int n = 0; n < 3; n++) { float foot = n == 2 ? uFoot.y : uFoot.x; vec2 q = (f - vec2(uLamp[n].x + w * 9., 2. * foot - uLamp[n].y)) / (uLamp[n].z * vec2(.34, 1.5)); c += vec3(1., .62, .28) * uLamp[n].w * exp(-dot(q, q)) * .55 * (1. + w * 1.6); }
  return c;
}

void main() {
  vec2 f = vec2(gl_FragCoord.x, uRes.y - gl_FragCoord.y);
  /* 远景只跟着镜头的方向转，不跟着推拉放大：推近的是她，天还是那么远 */
  vec2 b = uBack.xy + (f - uAnchor) / uBack.z;
  float wake = wakeAt(b), r = length(b - uDisc.xy);
  vec3 col = b.y < HOR ? sky(b, false) : ground(f, b, wake);
  /* 那道拱隔着一点水上的雾；摆设就在眼前 */
  vec4 g = f.y < uFoot.x ? wall(uGate, uGateAt, f, wake, true) : vec4(0.);
  g.rgb = mix(g.rgb, uLow * g.a, .07 * (1. - uRoom) * uAir.z * exp(-max(uFoot.x - f.y, 0.) / uRes.y * 5.));
  g.rgb += uDisk * wake * g.a * exp(-r / 460.) * .13;
  col = col * (1. - g.a) + g.rgb;
  vec4 l = f.y < uFoot.y ? wall(uLog, uLogAt, f, wake, false) : vec4(0.);
  col = col * (1. - l.a) + l.rgb;
  for (int n = 0; n < 3; n++) { float q = length(f - uLamp[n].xy) / uLamp[n].z; col += vec3(1., .66, .32) * uLamp[n].w * (exp(-q * q * 14.) * .55 + exp(-q * 2.6) * .16); }
  vec2 vg = (f / uRes - .5) * vec2(1.1, 1.25);
  col *= 1.03 - dot(vg, vg) * .46;
  col *= 1. - vec3(.25, .21, .13) * uAir.z * (uHush.x * smoothstep(.66, .18, f.x / uRes.x) + uHush.y * smoothstep(.44, .14, f.y / uRes.y));
  /* 一点颗粒，避免暗部出现色带 */
  col += (fract(52.9829189 * fract(dot(f, vec2(.06711056, .00583715)))) - .5) / 160.;
  o = vec4(col, 1.);
}
