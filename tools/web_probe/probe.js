// Test-only observer for the Web build: records everything the Unity loader and the
// player print to the browser console, plus per-program WebGL draw statistics, so a
// smoke test can read them back from the page.
// Loaded only by the generated probe page (make_probe.py), never by the release index.html.
(function () {
  var log = (window.__probeLog = []);
  var cap = 6000;
  function text(a) {
    try {
      if (a instanceof Error) return a.name + ": " + a.message + "\n" + (a.stack || "");
      if (typeof a === "string") return a;
      if (a && a.nodeName) return "<" + a.nodeName + ">";
      return JSON.stringify(a);
    } catch (e) {
      return String(a);
    }
  }
  function push(type, args) {
    if (log.length >= cap) return;
    var parts = [];
    for (var i = 0; i < args.length; i++) parts.push(text(args[i]));
    log.push({ t: Math.round(performance.now()), type: type, msg: parts.join(" ") });
  }
  ["log", "info", "warn", "error", "debug"].forEach(function (k) {
    var orig = console[k].bind(console);
    console[k] = function () {
      push(k === "debug" ? "log" : k, arguments);
      orig.apply(null, arguments);
    };
  });
  window.addEventListener("error", function (e) {
    push("exception", [e.message + " @ " + e.filename + ":" + e.lineno]);
  });
  window.addEventListener("unhandledrejection", function (e) {
    push("rejection", [e.reason instanceof Error ? e.reason : text(e.reason)]);
  });

  // ---- WebGL draw statistics (draw calls and triangles per linked program) ----
  var stats = (window.__glStats = { frames: 0, draws: 0, tris: 0, programs: [], glErrors: [], resets: 0 });
  var raf = window.requestAnimationFrame.bind(window);
  // Colours of a 5x3 grid read from the default framebuffer at the end of a tick (the
  // presented frame), for the first ticks and then once every 30 ticks.
  stats.frameSamples = [];
  function sampleDefault(label) {
    var gl = stats.ctx;
    if (!gl) return null;
    var prev = gl.getParameter(gl.FRAMEBUFFER_BINDING);
    var vp = [0, 0, gl.drawingBufferWidth, gl.drawingBufferHeight];
    var buf = new Uint8Array(4);
    var out = [];
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    for (var j = 0; j < 3; j++) {
      var row = [];
      for (var i = 0; i < 5; i++) {
        var x = Math.round(vp[2] * (0.1 + 0.2 * i)), y = Math.round(vp[3] * (0.15 + 0.35 * j));
        gl.readPixels(x, y, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, buf);
        row.push(("0" + buf[0].toString(16)).slice(-2) + ("0" + buf[1].toString(16)).slice(-2) + ("0" + buf[2].toString(16)).slice(-2));
      }
      out.push(row.join(" "));
    }
    gl.bindFramebuffer(gl.FRAMEBUFFER, prev);
    return out;
  }
  window.requestAnimationFrame = function (cb) {
    return raf(function (t) {
      stats.frames++;
      mark();
      tick = { t: Math.round(performance.now()), draws: 0, progs: [] };
      stats.timeline.push(tick);
      if (stats.timeline.length > 180) stats.timeline.shift();
      var r = cb(t);
      if (stats.frameSamples.length < 40 || stats.frames % 30 === 0) {
        stats.frameSamples.push({ frame: stats.frames, t: Math.round(performance.now()), end: Math.round(performance.now()), progs: tick.progs.slice(), draws: tick.draws, px: sampleDefault() });
      }
      return r;
    });
  };
  window.__glReset = function () {
    stats.draws = 0;
    stats.tris = 0;
    stats.programs.forEach(function (p) {
      p.draws = 0;
      p.tris = 0;
      p.viewport = null;
    });
    stats.glErrors.length = 0;
    stats.resets++;
  };
  // per animation-frame timeline (last 180 ticks): time, total draws, programs touched
  // Experiment switch: "#cmp=NEVER" makes every depth-comparison sampler fail, so any surface
  // that really reads a shadow map inside the shadow range turns dark. "#cmp=ALWAYS" turns them lit.
  var cmpMatch = /[#&]cmp=([A-Z]+)/.exec(location.hash);
  if (cmpMatch && window.WebGL2RenderingContext) stats.overrideCompare = window.WebGL2RenderingContext[cmpMatch[1]] || null;
  stats.invalidates = [];
  var invMatch = /[#&]noinv/.test(location.hash);
  stats.noInvalidate = !!invMatch;
  stats.timeline = [];
  var tick = null;
  function mark() {
    if (tick) tick.end = Math.round(performance.now());
  }
  var MARKERS = [
    "_MainLightPosition", "_MainLightColor", "unity_SHAr", "_BaseMap", "_SurfaceType",
    "SHADER_API_GLES3", "_BlitTexture", "_CameraDepthAttachment", "_SCREEN_SPACE_OCCLUSION",
    "_TaaFrameInfo", "TEXTURE2D_X", "unity_Vertex", "_ScaledScreenParams", "_Color",
    "_ProjectionParams", "hlslcc", "SHADER_LIBRARY", "URP", "Core",
    // shadow passes: casters, the comparison samplers of the receivers and their constants
    "_ShadowBias", "_LightDirection", "_LightPosition", "_MainLightShadowParams", "_MainLightWorldToShadow",
    "_MainLightShadowOffset0", "_AdditionalLightsWorldToShadow", "_AdditionalShadowParams", "_AdditionalShadowOffset0",
    "hlslcc_zcmp_MainLightShadowmapTexture", "hlslcc_zcmp_AdditionalLightsShadowmapTexture", "unity_ShadowMasks",
    "_ShadowmapTexture", "_CameraDepthTexture"
  ];
  function describe(src) {
    var head = (src || "").replace(/\s+/g, " ").slice(0, 160);
    var found = MARKERS.filter(function (m) { return src.indexOf(m) >= 0; });
    return { head: head, markers: found, len: (src || "").length };
  }
  var FMT = { 33321: "R8SN", 33326: "R32F", 36176: "R16F", 33319: "RG8", 33327: "RG16F", 33329: "RG32F", 36177: "RG16F", 32854: "RGBA4", 32856: "RGB5_A1",
    36194: "RGB565", 32857: "RGB10_A2", 34842: "RGBA16F", 34836: "RGBA32F", 35898: "R11F_G11F_B10F", 35901: "RGB9_E5", 35907: "SRGB8_ALPHA8", 36259: "SRGB8_ALPHA8", 6407: "RGB8", 6408: "RGBA8",
    33189: "DEPTH_COMPONENT16", 33190: "DEPTH_COMPONENT24", 36012: "DEPTH_COMPONENT32F", 35056: "DEPTH24_STENCIL8", 36013: "DEPTH32F_STENCIL8", 34041: "DEPTH_STENCIL" };
  var SAMPLER_KINDS = { 35678: "2D", 35679: "3D", 35680: "Cube", 35682: "2DShadow", 35683: "2DArray", 36289: "2DArray", 36292: "2DArrayShadow", 36293: "CubeShadow" };
  stats.fmt = new Map();
  stats.fbTex = new Map();
  function boundTexture(gl, target) {
    var what = ({ 3553: gl.TEXTURE_BINDING_2D, 34067: gl.TEXTURE_BINDING_CUBE_MAP, 35866: gl.TEXTURE_BINDING_2D_ARRAY, 32879: gl.TEXTURE_BINDING_3D })[target];
    return what ? gl.getParameter(what) : null;
  }
  function texLabel(tex) {
    if (!tex.__probeTexN) tex.__probeTexN = ++stats.texN;
    return "tex#" + tex.__probeTexN + " " + (stats.fmt.get(tex) || "untracked");
  }
  // Where a draw goes: the default framebuffer, or a texture/renderbuffer-backed one named by its attachments.
  function targetLabel(gl) {
    var fb = gl.getParameter(gl.FRAMEBUFFER_BINDING);
    if (!fb) return "default";
    var att = stats.fbTex.get(fb);
    if (!att) return "fbo?";
    var parts = [];
    if (att.depth) parts.push("depth=" + (att.depth.__probeRb ? "renderbuffer" : texLabel(att.depth)));
    if (att.color) parts.push("color=" + texLabel(att.color));
    return "fbo " + (parts.length ? parts.join(" ") : "no attachments");
  }
  // Sampler uniforms of a program that deal with shadows or depth, and what each one reads.
  function samplerState(gl, prog, proto) {
    var out = [];
    var prevUnit = gl.getParameter(gl.ACTIVE_TEXTURE);
    try {
      var nu = gl.getProgramParameter(prog, gl.ACTIVE_UNIFORMS) || 0;
      for (var u = 0; u < nu; u++) {
        var info = gl.getActiveUniform(prog, u);
        if (!info || !/zcmp|Shadow|Depth/i.test(info.name)) continue;
        var kind = SAMPLER_KINDS[info.type];
        var name = info.name.replace(/\[0\]$/, "");
        if (!kind) { out.push(name + ":(type " + info.type + ")"); continue; }
        var loc = gl.getUniformLocation(prog, info.name);
        var unit = loc ? gl.getUniform(prog, loc) : null;
        if (typeof unit !== "number") { out.push(name + ":" + kind + " unset"); continue; }
        var target = kind.indexOf("Cube") === 0 ? gl.TEXTURE_CUBE_MAP : (kind === "2DArray" ? gl.TEXTURE_2D_ARRAY : gl.TEXTURE_2D);
        gl.activeTexture(gl.TEXTURE0 + unit);
        var tex = boundTexture(gl, target);
        var line = name + ":" + kind + "@unit" + unit + " -> " + (tex ? texLabel(tex) : "NULL");
        if (tex && kind.indexOf("Shadow") > 0) {
          // how the comparison sampler treats the depth texture
          line += " compareMode=" + gl.getTexParameter(target, gl.TEXTURE_COMPARE_MODE) + " compareFunc=" + gl.getTexParameter(target, gl.TEXTURE_COMPARE_FUNC)
            + " min=" + gl.getTexParameter(target, gl.TEXTURE_MIN_FILTER) + " mag=" + gl.getTexParameter(target, gl.TEXTURE_MAG_FILTER);
        }
        out.push(line);
      }
    } catch (e) {
      out.push("samplerState failed: " + e.message);
    }
    try {
      gl.activeTexture(prevUnit);
      if (proto.__probeOrigGetError) { while (proto.__probeOrigGetError.call(gl)) { /* drop errors these queries may raise */ } }
    } catch (e) {
      // the observer must never break the player
    }
    return out;
  }
  // Values of the matrix/vector uniforms a program was drawn with: plain uniforms and the ones
  // the shader compiler placed in uniform blocks (read back from the bound buffer range).
  function uniformState(gl, prog) {
    var out = {};
    try {
      var nu = gl.getProgramParameter(prog, gl.ACTIVE_UNIFORMS) || 0;
      var blockCache = {};
      for (var u = 0; u < nu; u++) {
        var info = gl.getActiveUniform(prog, u);
        if (!info) continue;
        var base = info.name.replace(/\[0\]$/, "");
        if (!/unity_MatrixVP$|unity_MatrixV$|unity_MatrixP$|WorldToShadow|MainLightShadowParams$|_ShadowBias$|_LightDirection$|_LightPosition$|_WorldSpaceCameraPos$|_ZBufferParams$|_MainLightPosition$|MainLightShadowOffset/.test(base)) continue;
        var n = Math.min(info.size || 1, 6);
        var blockIdx = gl.getActiveUniforms(prog, [u], gl.UNIFORM_BLOCK_INDEX)[0];
        if (blockIdx < 0) {   // -1: a plain uniform
          for (var i = 0; i < n; i++) {
            var loc = gl.getUniformLocation(prog, n > 1 ? base + "[" + i + "]" : info.name);
            if (!loc && n === 1) loc = gl.getUniformLocation(prog, base);
            if (!loc) { out[base + "[" + i + "]"] = "no location"; continue; }
            var v = gl.getUniform(prog, loc);
            out[n > 1 ? base + "[" + i + "]" : base] = typeof v === "number" ? +v.toFixed(5) : Array.prototype.map.call(v, function (x) { return +x.toFixed(4); });
          }
          continue;
        }
        var blk = blockCache[blockIdx];
        if (!blk) {
          var binding = gl.getActiveUniformBlockParameter(prog, blockIdx, gl.UNIFORM_BLOCK_BINDING);
          blk = blockCache[blockIdx] = {
            name: gl.getActiveUniformBlockName(prog, blockIdx),
            buffer: gl.getIndexedParameter(gl.UNIFORM_BUFFER_BINDING, binding),
            start: gl.getIndexedParameter(gl.UNIFORM_BUFFER_START, binding),
            size: gl.getIndexedParameter(gl.UNIFORM_BUFFER_SIZE, binding)
          };
        }
        var offset = gl.getActiveUniforms(prog, [u], gl.UNIFORM_OFFSET)[0];
        var arrayStride = gl.getActiveUniforms(prog, [u], gl.UNIFORM_ARRAY_STRIDE)[0];
        var key = base + " {" + blk.name + " range=" + blk.start + "+" + blk.size + " off=" + offset + " vec4s=" + info.size + "}";
        if (!blk.buffer) { out[key] = "no buffer bound"; continue; }
        var prevBuf = gl.getParameter(gl.COPY_READ_BUFFER_BINDING);
        gl.bindBuffer(gl.COPY_READ_BUFFER, blk.buffer);
        // a buffer bound with bindBufferBase() reports size 0: it means "the whole buffer"
        var bytes = blk.size > 0 ? blk.size : gl.getBufferParameter(gl.COPY_READ_BUFFER, gl.BUFFER_SIZE) - blk.start;
        var f32 = new Float32Array(bytes / 4);
        gl.getBufferSubData(gl.COPY_READ_BUFFER, blk.start, f32);
        gl.bindBuffer(gl.COPY_READ_BUFFER, prevBuf);
        key = base + " {LightShadows bytes=" + bytes + " off=" + offset + "}";
        // a matrix arrives as vec4 columns (one per column); group them
        var total = Math.min(info.size || 1, 24);
        var perMatrix = /mtx4x4/.test(base) ? 4 : 1;
        for (var e = 0; e + perMatrix <= total; e += perMatrix) {
          var vals = [];
          for (var c = 0; c < perMatrix; c++) {
            for (var r = 0; r < 4; r++) {
              var ix = offset / 4 + (e + c) * (arrayStride / 4) + r;
              vals.push(ix < f32.length ? +f32[ix].toFixed(5) : null);
            }
          }
          out[key + (perMatrix > 1 ? " [matrix " + (e / 4) + "]" : "")] = vals;
        }
      }
    } catch (e) {
      out.error = e.message + " @ " + String(e.stack || "").split("\n").slice(0, 3).join(" | ");
    }
    return out;
  }
  stats.uniformState = uniformState;
  stats.samplerState = samplerState;
  function hookGl(proto) {
    if (!proto || proto.__probeHooked) return;
    proto.__probeHooked = true;
    var cur = null;
    var byProgram = new Map();
    // Colours and GL state read from the framebuffer that is bound when a program
    // draws for the first time in a tick: shows at which stage content appears or is lost.
    stats.stageSamples = [];
    function sampleCurrent(progId, what) {
      var gl = stats.ctx;
      if (!gl || stats.stageSamples.length > 400) return;
      var vp = gl.getParameter(gl.VIEWPORT);
      var buf = new Uint8Array(4);
      var out = [];
      for (var j = 0; j < 3; j++) {
        var row = [];
        for (var i = 0; i < 5; i++) {
          gl.readPixels(Math.round(vp[0] + vp[2] * (0.1 + 0.2 * i)), Math.round(vp[1] + vp[3] * (0.15 + 0.35 * j)), 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, buf);
          row.push(("0" + buf[0].toString(16)).slice(-2) + ("0" + buf[1].toString(16)).slice(-2) + ("0" + buf[2].toString(16)).slice(-2));
        }
        out.push(row.join(" "));
      }
      // a depth-only target (the shadow map) rejects readPixels; drop that error so the
      // player never sees an error the probe caused
      if (proto.__probeOrigGetError) proto.__probeOrigGetError.call(gl);
      stats.stageSamples.push({
        t: Math.round(performance.now()), frame: stats.frames, prog: progId, what: what, vp: vp.join("x"),
        fb: gl.getParameter(gl.FRAMEBUFFER_BINDING) ? "fbo" : "default",
        depthFunc: gl.getParameter(gl.DEPTH_FUNC), depthMask: gl.getParameter(gl.DEPTH_WRITEMASK),
        colorMask: Array.prototype.join.call(gl.getParameter(gl.COLOR_WRITEMASK), ""),
        stencil: gl.isEnabled(gl.STENCIL_TEST), stencilFunc: gl.isEnabled(gl.STENCIL_TEST) ? gl.getParameter(gl.STENCIL_FUNC) : -1,
        stencilRef: gl.isEnabled(gl.STENCIL_TEST) ? gl.getParameter(gl.STENCIL_REF) : -1,
        px: out
      });
    }
    function entry(p) {
      var e = byProgram.get(p);
      if (!e) {
        e = { id: stats.programs.length, link: null, info: null, draws: 0, tris: 0, firstDraw: null, vs: null, fs: null, lines: 0, firstT: null, lastT: null, prog: p };
        byProgram.set(p, e);
        stats.programs.push(e);
      }
      return e;
    }
    var shaderSrc = new Map();
    ["shaderSource", "attachShader", "linkProgram", "useProgram", "getProgramParameter", "getProgramInfoLog",
      "drawArrays", "drawElements", "drawArraysInstanced", "drawElementsInstanced", "getError",
      "texStorage2D", "texImage2D", "texStorage3D", "texStorage2DMultisample", "compressedTexImage2D", "renderbufferStorage",
      "framebufferTexture2D", "framebufferRenderbuffer", "framebufferTextureLayer", "texParameteri", "texParameterf", "invalidateFramebuffer"].forEach(function (name) {
      var orig = proto[name];
      if (name === "getError") proto.__probeOrigGetError = orig;
      proto[name] = function () {
        var a = arguments, r;
        if (!stats.ctx) stats.ctx = this;
        if (!stats.texN) stats.texN = 0;
        if (name === "texStorage2D") {
          var t0 = boundTexture(this, a[0]);
          if (t0) stats.fmt.set(t0, (FMT[a[2]] || ("0x" + (a[2] >>> 0).toString(16))) + " " + a[3] + "x" + a[4]);
        } else if (name === "texImage2D") {
          var t1 = boundTexture(this, a[0]);
          if (t1 && a.length >= 9) {
            stats.fmt.set(t1, (FMT[a[2]] || ("0x" + (a[2] >>> 0).toString(16))) + " " + a[3] + "x" + a[4]);
          } else if (t1 && a.length === 6) {
            // size taken from the source: a DOM element has width/height, a typed array only a byte count
            var src = a[5], dims = "?";
            if (src && src.width > 0 && src.height > 0) dims = src.width + "x" + src.height + " (from source)";
            else if (src && src.byteLength != null) dims = Math.round(Math.sqrt(src.byteLength / 4)) + "x? (from " + src.byteLength + " B)";
            stats.fmt.set(t1, (FMT[a[2]] || ("0x" + (a[2] >>> 0).toString(16))) + " " + dims);
          }
        } else if (name === "texParameteri" || name === "texParameterf") {
          // experiment: "#cmp=NEVER" (or ALWAYS, GREATER, ...) forces the depth compare function of every shadow map
          if (stats.overrideCompare && a[1] === this.TEXTURE_COMPARE_FUNC) a[2] = stats.overrideCompare;
        } else if (name === "invalidateFramebuffer") {
          // experiment: "#noinv" drops every invalidateFramebuffer() call (the shadow map's
          // "contents not needed" hints), to see whether the browser honours them too eagerly
          if (stats.invalidates.length < 400) stats.invalidates.push({ f: stats.frames, tgt: targetLabel(this), att: Array.prototype.map.call(a[1], function (x) { return x; }), call: stats.draws });
          if (stats.noInvalidate) return;
        } else if (name === "framebufferTextureLayer") {
          var fbL = this.getParameter(this.FRAMEBUFFER_BINDING);
          if (fbL) { var recL = stats.fbTex.get(fbL) || {}; if (a[1] === this.DEPTH_ATTACHMENT || a[1] === this.DEPTH_STENCIL_ATTACHMENT) recL.depth = a[3]; else recL.color = a[3]; stats.fbTex.set(fbL, recL); }
        } else if (name === "texStorage3D" || name === "texStorage2DMultisample") {
          var t3 = boundTexture(this, a[0]);
          var dims3 = name === "texStorage3D" ? a[3] + "x" + a[4] + "x" + a[5] + " array" : a[3] + "x" + a[4] + " msaa" + a[2];
          if (t3) stats.fmt.set(t3, (FMT[a[2]] || ("0x" + (a[2] >>> 0).toString(16))) + " " + dims3);
        } else if (name === "compressedTexImage2D") {
          var t4 = boundTexture(this, a[0]);
          if (t4) stats.fmt.set(t4, "compressed 0x" + (a[2] >>> 0).toString(16) + " " + a[3] + "x" + a[4]);
        } else if (name === "renderbufferStorage") {
          var rb0 = this.getParameter(this.RENDERBUFFER_BINDING);
          if (rb0) { rb0.__probeRb = true; stats.fmt.set(rb0, (FMT[a[2]] || ("0x" + (a[2] >>> 0).toString(16))) + " " + a[3] + "x" + a[4]); }
        } else if (name === "framebufferTexture2D" || name === "framebufferRenderbuffer") {
          var fb0 = this.getParameter(this.FRAMEBUFFER_BINDING);
          if (fb0) {
            var rec = stats.fbTex.get(fb0) || {};
            // framebufferTexture2D(target, attachment, textarget, texture, level) and
            // framebufferRenderbuffer(target, attachment, renderbuffertarget, renderbuffer): the object is 4th
            var obj = a[3];
            if (obj && name === "framebufferRenderbuffer") obj.__probeRb = true;
            if (a[1] === this.DEPTH_ATTACHMENT || a[1] === this.DEPTH_STENCIL_ATTACHMENT) rec.depth = obj || null;
            else if (a[1] === this.COLOR_ATTACHMENT0) rec.color = obj || null;
            stats.fbTex.set(fb0, rec);
          }
        } else if (name === "shaderSource") {
          shaderSrc.set(a[0], String(a[1]));
        } else if (name === "attachShader") {
          var e0 = entry(a[0]);
          var d = describe(shaderSrc.get(a[1]));
          if (a[0] && proto.getShaderParameter.call(this, a[1], this.SHADER_TYPE) === this.VERTEX_SHADER) e0.vs = d; else e0.fs = d;
        } else if (name === "linkProgram") {
          entry(a[0]);
        } else if (name === "useProgram") {
          cur = a[0];
        } else if (name === "getProgramParameter") {
          r = orig.apply(this, a);
          if (a[1] === this.LINK_STATUS) entry(a[0]).link = r;
          return r;
        } else if (name === "getProgramInfoLog") {
          r = orig.apply(this, a);
          var e1 = entry(a[0]);
          if (r && e1.info !== r) e1.info = r;
          return r;
        } else if (name === "getError") {
          r = orig.apply(this, a);
          if (r && stats.glErrors.length < 20) stats.glErrors.push({ t: Math.round(performance.now()), err: r, program: cur ? entry(cur).id : -1 });
          return r;
        } else if (name.indexOf("draw") === 0) {
          var elements = name.indexOf("Elements") >= 0;
          var count = elements ? a[1] : a[2];
          var mode = a[0], instances = name.indexOf("Instanced") >= 0 ? (elements ? a[4] : a[3]) : 1;
          var tris = (mode === this.TRIANGLES ? count / 3 : (mode === this.TRIANGLE_STRIP || mode === this.TRIANGLE_FAN ? Math.max(0, count - 2) : 0)) * instances;
          stats.draws++;
          stats.tris += tris;
          if (tick) tick.draws++;
          var now = Math.round(performance.now());
          if (cur) {
            var e2 = entry(cur);
            if (!e2.firstT) e2.firstT = now;
            e2.lastT = now;
            if (tick && tick.progs.indexOf(e2.id) < 0) {
              tick.progs.push(e2.id);
              if (stats.frames < 40 || stats.frames % 60 === 0) sampleCurrent(e2.id, "first-draw-in-tick");
            }
            e2.draws++;
            e2.tris += tris;
            if (!e2.targets) {
              // once per program: what its shadow samplers read, and where it draws
              e2.targets = {};
              e2.samplers = samplerState(this, cur, proto);
              e2.uniforms = uniformState(this, cur);
              e2.uniformLog = [];
            }
            if (e2.uniformLog && (e2.uniformLog.length === 0 || stats.frames - e2.uniformLog[e2.uniformLog.length - 1].frame >= 60) && e2.uniformLog.length < 4) {
              e2.uniformLog.push({ frame: stats.frames, u: uniformState(this, cur) });
            }
            var tgt = targetLabel(this);
            e2.targets[tgt] = (e2.targets[tgt] || 0) + 1;
            if (!e2.fbStatus && tgt !== "default") {
              e2.fbStatus = this.checkFramebufferStatus(this.FRAMEBUFFER);
              if (proto.__probeOrigGetError) { while (proto.__probeOrigGetError.call(this)) { /* drop errors the query may raise */ } }
            }
            if (!e2.firstDraw) {
              e2.firstDraw = {
                viewport: Array.prototype.slice.call(proto.getParameter.call(this, this.VIEWPORT)),
                depthTest: proto.isEnabled.call(this, this.DEPTH_TEST),
                cullFace: proto.isEnabled.call(this, this.CULL_FACE),
                blend: proto.isEnabled.call(this, this.BLEND),
                scissor: proto.isEnabled.call(this, this.SCISSOR_TEST),
                fb: proto.getParameter.call(this, this.FRAMEBUFFER_BINDING) ? "fbo" : "default"
              };
            }
          }
        }
        return orig.apply(this, a);
      };
    });
  }
  if (window.WebGL2RenderingContext) hookGl(WebGL2RenderingContext.prototype);
  if (window.WebGLRenderingContext) hookGl(WebGLRenderingContext.prototype);
})();

// ---- Optional trace of the first draw the browser rejects ----
// Active when the page URL contains "#trace": records framebuffer binds / clears / draw
// runs, checks the first draws of each run with getError, prints the full binding state of
// the first draw that returns an error, then switches itself off.
(function () {
  if (!/#trace/.test(location.hash)) return;
  var st = { on: true, runCheck: 0, lastKey: "", fbN: 0, fbIds: new Map(), texN: 0, color: null, depth: null, ticks: 0, draws: 0, runs: 0, err: 0 };
  var SAMPLERS = { 35678: "2D", 35679: "3D", 35680: "CUBE", 35682: "2DShadow", 35683: "2DArray", 36289: "2DArray", 36291: "2DArrayShadow", 36292: "2DArrayShadow", 36293: "CubeShadow", 36294: "ISampler2D", 36295: "ISampler3D", 36296: "ISamplerCube", 36297: "ISampler2DArray", 36298: "ISampler2DArrayShadow", 36299: "ISamplerCubeShadow", 36300: "USampler2D", 36301: "USampler3D", 36302: "USamplerCube", 36303: "USampler2DArray", 36306: "USampler2DArrayShadow", 36307: "USamplerCubeShadow" };
  var FMT = { 9603: "R8", 33321: "R8SN", 33323: "R32I", 33326: "R32F", 36176: "R16F", 33319: "RG8", 33329: "RG32F", 36177: "RG16F", 32854: "RGBA4", 32856: "RGB5_A1", 36194: "RGB565", 32857: "RGB10_A2", 34842: "RGBA16F", 34836: "RGBA32F", 35898: "R11F_G11F_B10F", 35901: "RGB9_E5", 35907: "SRGB8_ALPHA8", 36208: "R11F_G11F_B10F", 36214: "RGB9_E5", 33189: "DEPTH_COMPONENT16", 33190: "DEPTH_COMPONENT24", 36012: "DEPTH_COMPONENT32F", 34041: "DEPTH_STENCIL", 35056: "DEPTH24_STENCIL8", 36013: "DEPTH32F_STENCIL8", 36259: "SRGB8_ALPHA8", 35901: "R8G8B8A8_SRGB" };
  function name(obj, map, prefix) { return prefix + (map.get(obj) || (map.set(obj, ++st[prefix]) && map.get(obj))); }
  function texInfo(gl, unit, tex, targetName) {
    var target = ({ "2D": gl.TEXTURE_2D, "3D": gl.TEXTURE_3D, "CUBE": gl.TEXTURE_CUBE_MAP, "2DArray": gl.TEXTURE_2D_ARRAY })[targetName];
    if (!target) return "?" + targetName;
    var prev = gl.getParameter(gl.ACTIVE_TEXTURE);
    gl.activeTexture(gl.TEXTURE0 + unit);
    var fmt = tex ? gl.getTexParameter(target, gl.TEXTURE_IMMUTABLE_FORMAT) : -1;
    var info = (FMT[fmt] || fmt) + " immutableLevels=" + (tex ? gl.getTexParameter(target, gl.TEXTURE_IMMUTABLE_LEVELS) : "-")
      + " min=" + (tex ? gl.getTexParameter(target, gl.TEXTURE_MIN_FILTER) : "-") + " mag=" + (tex ? gl.getTexParameter(target, gl.TEXTURE_MAG_FILTER) : "-")
      + " compareMode=" + (tex ? gl.getTexParameter(target, gl.TEXTURE_COMPARE_MODE) : "-") + " compareFunc=" + (tex ? gl.getTexParameter(target, gl.TEXTURE_COMPARE_FUNC) : "-")
      + " samplerObj=" + (gl.getSampler ? "n/a" : "");
    gl.activeTexture(prev);
    return info;
  }
  function dumpDraw(gl, a, fn, prog) {
    var out = [];
    var elements = fn.indexOf("Elements") >= 0;
    out.push("draw " + fn + " count=" + (elements ? a[1] : a[2]) + " type=" + (elements ? a[2] : "-") + " offset=" + (elements ? a[3] : 0) + " instances=" + (fn.indexOf("Instanced") >= 0 ? (elements ? a[4] : a[3]) : 1));
    var ib = gl.getParameter(gl.ELEMENT_ARRAY_BUFFER_BINDING);
    if (ib) out.push("index buffer " + gl.getBufferParameter(gl.ELEMENT_ARRAY_BUFFER, gl.BUFFER_SIZE) + " B");
    var prevAB = gl.getParameter(gl.ARRAY_BUFFER_BINDING);
    var n = gl.getParameter(gl.MAX_VERTEX_ATTRIBS);
    for (var i = 0; i < n; i++) {
      var buf = gl.getVertexAttrib(i, gl.VERTEX_ATTRIB_ARRAY_BUFFER_BINDING);
      if (!buf) continue;
      gl.bindBuffer(gl.ARRAY_BUFFER, buf);
      var size = gl.getBufferParameter(gl.ARRAY_BUFFER, gl.BUFFER_SIZE);
      out.push("attrib" + i + (gl.getVertexAttrib(i, gl.VERTEX_ATTRIB_ARRAY_ENABLED) ? "+" : "-") + " type" + gl.getVertexAttrib(i, gl.VERTEX_ATTRIB_ARRAY_TYPE) + "x" + gl.getVertexAttrib(i, gl.VERTEX_ATTRIB_ARRAY_SIZE) + " stride" + gl.getVertexAttrib(i, gl.VERTEX_ATTRIB_ARRAY_STRIDE) + " off" + gl.getVertexAttribOffset(i, gl.VERTEX_ATTRIB_ARRAY_POINTER) + " buf" + size);
    }
    gl.bindBuffer(gl.ARRAY_BUFFER, prevAB);
    if (prog) {
      var nu = gl.getProgramParameter(prog, gl.ACTIVE_UNIFORMS), units = [];
      for (var u = 0; u < nu; u++) {
        var info = gl.getActiveUniform(prog, u);
        var kind = SAMPLERS[info.type];
        if (!kind) continue;
        var unit = gl.getUniform(prog, gl.getUniformLocation(prog, info.name));
        var tn = kind.indexOf("Cube") === 0 ? "CUBE" : (kind.indexOf("2DArray") === 0 || kind === "3D") ? "2DArray" : "2D";
        var bound = null;
        // bindings are per texture unit: select the sampler's unit before asking what is bound there
        if (typeof unit === "number") {
          var prevUnit = gl.getParameter(gl.ACTIVE_TEXTURE);
          gl.activeTexture(gl.TEXTURE0 + unit);
          bound = tn === "CUBE" ? gl.getParameter(gl.TEXTURE_BINDING_CUBE_MAP) : tn === "2DArray" ? gl.getParameter(gl.TEXTURE_BINDING_2D_ARRAY) : gl.getParameter(gl.TEXTURE_BINDING_2D);
          gl.activeTexture(prevUnit);
        }
        var rec = bound && st.fmt.get(bound);
        units.push(info.name.replace(/\[0\]$/, "") + ":" + kind + "@unit" + unit + " -> tex#" + (bound ? (bound.__probeTexN || (bound.__probeTexN = ++st.texN)) : "NULL") + " alloc=" + (rec || "untracked") + " " + (bound ? texInfo(gl, unit, bound, tn) : ""));
      }
      out.push("samplers {" + units.join(" || ") + "}");
    }
    var fb = gl.getParameter(gl.FRAMEBUFFER_BINDING);
    if (fb) {
      var att = [];
      [gl.COLOR_ATTACHMENT0, gl.DEPTH_ATTACHMENT].forEach(function (slot) {
        var objType = gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER, slot, gl.FRAMEBUFFER_ATTACHMENT_OBJECT_TYPE);
        if (objType === gl.NONE) { att.push((slot === gl.COLOR_ATTACHMENT0 ? "color" : "depth") + ":none"); return; }
        var obj = objType === gl.NONE ? null : gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER, slot, gl.FRAMEBUFFER_ATTACHMENT_OBJECT_NAME);
        att.push((slot === gl.COLOR_ATTACHMENT0 ? "color" : "depth") + ":" + (objType === gl.NONE ? "none" : objType === gl.RENDERBUFFER ? "renderbuffer" : "tex#" + (obj.__probeTexN || (obj.__probeTexN = ++st.texN)) + " alloc=" + (st.fmt.get(obj) || "untracked")));
      });
      out.push("draw framebuffer status " + gl.checkFramebufferStatus(gl.FRAMEBUFFER) + " " + att.join(" "));
    }
    while (gl.getError()) { /* drop errors the dump itself may raise */ }
    return out.join("\n[PROBE]     ");
  }
  function hook(proto) {
    if (!proto || proto.__probeTraceHooked) return;
    proto.__probeTraceHooked = true;
    var cur = null, progN = 0;
    st.fmt = new Map();
    st.fbTex = new Map();
    var FORMATS = { 33321: "R32I", 33326: "R32F", 36176: "R16F", 33319: "RG8", 33327: "RG16F", 36177: "RG16F", 32854: "RGBA4", 32856: "RGB5_A1", 36194: "RGB565", 32857: "RGB10_A2", 34842: "RGBA16F", 34836: "RGBA32F", 35898: "R11F_G11F_B10F", 35901: "RGB9_E5", 35907: "SRGB8_ALPHA8", 36259: "SRGB8_ALPHA8", 33189: "DEPTH_COMPONENT16", 33190: "DEPTH_COMPONENT24", 36012: "DEPTH_COMPONENT32F", 35056: "DEPTH24_STENCIL8", 36013: "DEPTH32F_STENCIL8", 6402: "DEPTH_COMPONENT", 6407: "RGB", 6408: "RGBA", 6409: "LUMINANCE", 6410: "LUMINANCE_ALPHA", 36194: "RGB10_A2" };
    function note(tex, internalformat, w, h) { if (tex && !st.fmt.has(tex)) st.fmt.set(tex, (FORMATS[internalformat] || ("0x" + (internalformat >>> 0).toString(16))) + " " + w + "x" + h); }
    ["texStorage2D", "texImage2D"].forEach(function (fn) {
      var orig = proto[fn];
      proto[fn] = function () {
        var a = arguments;
        try {
          if (fn === "texStorage2D") note(a[0] === this.TEXTURE_2D ? st.lastBound2D : null, a[2], a[3], a[4]); // trace-only table
          else if (a.length >= 9) note(st.lastBound2D, a[2], a[3], a[4]);
        } catch (e) { /* ignore */ }
        return orig.apply(this, a);
      };
    });
    (function () {
      var orig = proto.bindTexture;
      proto.bindTexture = function (target, tex) { if (target === this.TEXTURE_2D) st.lastBound2D = tex; return orig.apply(this, arguments); };
      var origAtt = proto.framebufferTexture2D;
      proto.framebufferTexture2D = function (target, attachment, textarget, tex, level) {
        var fb = this.getParameter(this.FRAMEBUFFER_BINDING);
        if (fb) { var a2 = st.fbTex.get(fb) || {}; if (attachment === this.DEPTH_ATTACHMENT || attachment === this.DEPTH_STENCIL_ATTACHMENT) a2.depth = tex; else if (attachment === this.COLOR_ATTACHMENT0) a2.color = tex; st.fbTex.set(fb, a2); }
        return origAtt.apply(this, arguments);
      };
    })();
    ["bindFramebuffer", "clearColor", "clearDepth", "clear", "useProgram", "viewport",
      "drawArrays", "drawElements", "drawArraysInstanced", "drawElementsInstanced"].forEach(function (fn) {
      var orig = proto[fn];
      proto[fn] = function () {
        var a = arguments, gl = this;
        if (!st.on) return orig.apply(this, a);
        if (fn === "useProgram") cur = a[0];
        if (fn === "bindFramebuffer" || fn === "useProgram" || fn === "viewport") st.lastKey = "";
        else if (fn === "clearColor") st.color = [a[0], a[1], a[2], a[3]];
        else if (fn === "clearDepth") st.depth = a[0];
        else if (fn === "clear") st.lastKey = "";
        else if (fn.indexOf("draw") === 0) {
          var key = (cur ? cur.__probeId : "?") + "|" + (gl.getParameter(gl.FRAMEBUFFER_BINDING) ? "fbo" : "default") + "|" + Array.prototype.join.call(gl.getParameter(gl.VIEWPORT), "x");
          if (key !== st.lastKey) {
            st.lastKey = key;
            st.runCheck = 4;
            st.runs++;
          }
          st.draws++;
          var r = orig.apply(gl, a);
          if (st.runCheck > 0) {
            st.runCheck--;
            var err = gl.getError();
            if (err) {
              st.err++;
              st.on = false;
              console.log("[PROBE] GL ERROR " + err + " after draw #" + st.draws + " (run " + st.runs + "):\n[PROBE]     " + dumpDraw(gl, a, fn, cur));
            }
          }
          return r;
        }
        return orig.apply(this, a);
      };
    });
    ["linkProgram", "getProgramParameter"].forEach(function (fn) {
      var orig = proto[fn];
      proto[fn] = function () {
        var a = arguments, r = orig.apply(this, a);
        if (a[0] && a[0].__probeId === undefined) a[0].__probeId = ++progN;
        return r;
      };
    });
  }
  if (window.WebGL2RenderingContext) hook(WebGL2RenderingContext.prototype);
  if (window.WebGLRenderingContext) hook(WebGLRenderingContext.prototype);
})();

// ---- Optional GL call log of the shadow pass ----
// Active when the page URL contains "#gllog": wraps every WebGL call of the player's context,
// records the calls between the first shadow-map-sized viewport of a frame and the draws that
// follow, and prints the shadow framebuffer's attachments. Test-only; slows the player down.
(function () {
  if (!/#gllog/.test(location.hash)) return;
  var L = { on: false, done: false, log: [], n: 0, ids: new Map() };
  window.__glLog = L;
  function id(obj, prefix) {
    if (!obj) return "null";
    if (!L.ids.has(obj)) L.ids.set(obj, prefix + (L.n++));
    return L.ids.get(obj);
  }
  function arg(v) {
    if (v == null) return String(v);
    if (typeof v === "number" || typeof v === "boolean" || typeof v === "string") return String(v);
    if (ArrayBuffer.isView(v)) return "<" + v.constructor.name + " " + v.byteLength + "B>";
    if (v instanceof WebGLTexture) return id(v, "tex");
    if (v instanceof WebGLFramebuffer) return id(v, "fbo");
    if (v instanceof WebGLRenderbuffer) return id(v, "rb");
    if (v instanceof WebGLBuffer) return id(v, "buf");
    if (v instanceof WebGLProgram) return id(v, "prog");
    if (v instanceof WebGLVertexArrayObject) return id(v, "vao");
    if (v instanceof WebGLSampler) return id(v, "smp");
    return "<obj>";
  }
  var KEEP = { viewport: 1, scissor: 1, clearColor: 1, clearDepth: 1, clear: 1, bindFramebuffer: 1, framebufferTexture2D: 1,
    framebufferRenderbuffer: 1, framebufferTextureLayer: 1, drawBuffers: 1, drawElements: 1, drawArrays: 1, depthMask: 1, depthFunc: 1,
    enable: 1, disable: 1, cullFace: 1, frontFace: 1, colorMask: 1, texStorage2D: 1, texImage2D: 1, bindTexture: 1, activeTexture: 1,
    bindRenderbuffer: 1, renderbufferStorage: 1, useProgram: 1, depthRange: 1, polygonOffset: 1, texParameteri: 1, texParameterf: 1, readBuffer: 1,
    texStorage2D: 1, texImage2D: 1, texStorage3D: 1, invalidateFramebuffer: 1, deleteTexture: 1, deleteFramebuffer: 1,
    blitFramebuffer: 1, copyTexSubImage2D: 1, texSubImage2D: 1 };
  function wrap(proto) {
    if (!proto || proto.__probeLogHooked) return;
    proto.__probeLogHooked = true;
    Object.getOwnPropertyNames(proto).forEach(function (name) {
      if (!KEEP[name]) return;
      var d = Object.getOwnPropertyDescriptor(proto, name);
      if (!d || typeof d.value !== "function") return;   // accessors (canvas, buffer sizes) are not calls
      var orig = d.value;
      proto[name] = function () {
        var a = arguments, gl = this, rec = null;
        if (!L.done) {
          if (name === "viewport" && a[2] === a[3] && a[2] >= 512 && a[2] <= 4096 && !L.on) {
            L.on = true;
            var fb = gl.getParameter(gl.FRAMEBUFFER_BINDING);
            L.log.push("--- viewport " + Array.prototype.join.call(a, ",") + " at " + Math.round(performance.now()) + "ms, bound " + (fb ? id(fb, "fbo") : "default")
              + " [depth att: " + attInfo(gl, gl.DEPTH_ATTACHMENT) + "; colour att: " + attInfo(gl, gl.COLOR_ATTACHMENT0) + "]"
              + " clearDepth=" + gl.getParameter(gl.DEPTH_CLEAR_VALUE) + " depthMask=" + gl.getParameter(gl.DEPTH_WRITEMASK) + " depthFunc=" + gl.getParameter(gl.DEPTH_FUNC));
          }
          if (name === "bindFramebuffer" && a[1] === null && L.on) L.frameEnds = (L.frameEnds || 0) + 1;
          if (L.on && L.log.length < 9000) {
            rec = name + "(" + Array.prototype.map.call(a, arg).join(",") + ")";
            if (name !== "drawElements" && name !== "drawArrays") {
              var fbNow = gl.getParameter(gl.FRAMEBUFFER_BINDING);
              rec += " [fbo " + (fbNow ? id(fbNow, "fbo") : "default") + "]";
            }
            if (name === "bindTexture" && a[1]) rec += " [unit " + (gl.getParameter(gl.ACTIVE_TEXTURE) - gl.TEXTURE0) + "]";
            if (name === "bindFramebuffer" && a[1]) rec += " [depth att: " + attInfo(gl, gl.DEPTH_ATTACHMENT) + "; colour att: " + attInfo(gl, gl.COLOR_ATTACHMENT0) + "]";
            L.log.push(rec);
          }
        }
        var r = orig.apply(gl, a);
        return r;
      };
    });
  }
  function attInfo(gl, slot) {
    try {
      var type = gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER, slot, gl.FRAMEBUFFER_ATTACHMENT_OBJECT_TYPE);
      if (type === gl.NONE) return "none";
      var obj = gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER, slot, gl.FRAMEBUFFER_ATTACHMENT_OBJECT_NAME);
      if (type === gl.RENDERBUFFER) {
        // a renderbuffer is described through the binding point: bind it, ask, put the old one back
        var prevRb = gl.getParameter(gl.RENDERBUFFER_BINDING);
        gl.bindRenderbuffer(gl.RENDERBUFFER, obj);
        var rbDesc = id(obj, "rb") + "(renderbuffer " + gl.getRenderbufferParameter(gl.RENDERBUFFER, gl.RENDERBUFFER_WIDTH) + "x"
          + gl.getRenderbufferParameter(gl.RENDERBUFFER, gl.RENDERBUFFER_HEIGHT) + " fmt " + gl.getRenderbufferParameter(gl.RENDERBUFFER, gl.RENDERBUFFER_INTERNAL_FORMAT) + ")";
        gl.bindRenderbuffer(gl.RENDERBUFFER, prevRb);
        return rbDesc;
      }
      var label = obj && obj.__probeTexN ? "tex#" + obj.__probeTexN : id(obj, "tex");
      return label + "(texture level " + gl.getFramebufferAttachmentParameter(gl.FRAMEBUFFER, slot, gl.FRAMEBUFFER_ATTACHMENT_TEXTURE_LEVEL) + ")";
    } catch (e) {
      return "?" + e.message;
    }
  }
  // the WebGL 1 entry points live on the base prototype, the WebGL 2 ones on the derived one
  if (window.WebGLRenderingContext) wrap(WebGLRenderingContext.prototype);
  if (window.WebGL2RenderingContext) wrap(WebGL2RenderingContext.prototype);
})();
