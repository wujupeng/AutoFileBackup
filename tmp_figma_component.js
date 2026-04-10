const gu = () => Promise.resolve().then(() => hu), { Fragment: Lt, jsx: u, jsxs: P } = globalThis.__GLOBALS__.ReactJSXRuntime;
"use" in globalThis.__GLOBALS__.React || (globalThis.__GLOBALS__.React.use = () => {
  throw new Error("`use` is not available in this version of React. Make currently only supports React 18, but `use` is only available in React 19+.");
});
function Ar(e) {
  const t = e?.props?._fgT, n = typeof t == "function" || typeof t == "string" || typeof t == "object" && t !== null && "$$typeof" in t;
  return globalThis.__GLOBALS__.React.isValidElement(e) && n;
}
function at(e) {
  return globalThis.__GLOBALS__.React.isValidElement(e) && e.type === "fg-txt";
}
function Rr(e) {
  const { _fgT: t, _fgS: n, _fgB: r, _fgD: o, ...a } = e.props;
  return globalThis.__GLOBALS__.React.createElement(t, {
    ...a,
    key: e.key
  }, a.children);
}
function ht(e) {
  return Ar(e) ? Rr(e) : at(e) ? e.props.children : e;
}
const rt = globalThis.__GLOBALS__.React.Children, Pe = {
  map(e, t, n) {
    return rt.map(e, (r, o) => {
      const a = ht(r);
      return at(r) ? null : t.call(n, a, o);
    });
  },
  forEach(e, t, n) {
    rt.forEach(e, (r, o) => {
      if (at(r))
        return;
      const a = ht(r);
      t.call(n, a, o);
    });
  },
  count(e) {
    let t = 0;
    return rt.forEach(e, (n) => {
      at(n) || t++;
    }), t;
  },
  toArray(e) {
    const t = [];
    return rt.forEach(e, (n) => {
      at(n) || t.push(ht(n));
    }), t;
  },
  only(e) {
    const t = rt.only(e);
    return ht(t);
  }
}, Zt = [
  "_fgT",
  "_fgS",
  "_fgB",
  "_fgD"
];
function Ra(e) {
  if (e == null || typeof e != "object") return e;
  const t = Object.keys(e);
  let n = !1;
  for (let o = 0; o < Zt.length; o++)
    if (Zt[o] in e) {
      n = !0;
      break;
    }
  if (!n) return e;
  const r = {};
  for (let o = 0; o < t.length; o++) {
    const a = t[o];
    Zt.indexOf(a) === -1 && (r[a] = e[a]);
  }
  return r;
}
const Vn = globalThis.__GLOBALS__.React.cloneElement, Ze = (e, ...t) => {
  if (Ar(e)) {
    const n = Rr(e), r = t[0];
    return r != null && typeof r == "object" && (t = [
      Ra(r),
      ...t.slice(1)
    ]), Vn(n, ...t);
  }
  return Vn(e, ...t);
}, _e = {
  ...globalThis.__GLOBALS__.React,
  Children: Pe,
  cloneElement: Ze
}, { Component: Ta, createContext: st, createElement: ce, createFactory: _a, createRef: Oa, forwardRef: M, Fragment: Dt, isValidElement: ct, lazy: Ia, memo: Ma, Profiler: La, PureComponent: Da, startTransition: Fa, StrictMode: za, Suspense: Ba, use: $a, useCallback: G, useContext: ft, useDebugValue: Wa, useDeferredValue: Va, useEffect: H, useId: Ha, useImperativeHandle: ja, useInsertionEffect: Ga, useLayoutEffect: Ft, useMemo: fe, useReducer: Tr, useRef: L, useState: I, useSyncExternalStore: Ua, useTransition: Ka, version: qa, __SECRET_INTERNALS_DO_NOT_USE_OR_YOU_WILL_BE_FIRED: Ya } = globalThis.__GLOBALS__.React, Xa = /* @__PURE__ */ Object.freeze(/* @__PURE__ */ Object.defineProperty({
  __proto__: null,
  Children: Pe,
  Component: Ta,
  Fragment: Dt,
  Profiler: La,
  PureComponent: Da,
  StrictMode: za,
  Suspense: Ba,
  __SECRET_INTERNALS_DO_NOT_USE_OR_YOU_WILL_BE_FIRED: Ya,
  cloneElement: Ze,
  createContext: st,
  createElement: ce,
  createFactory: _a,
  createRef: Oa,
  default: _e,
  forwardRef: M,
  isValidElement: ct,
  lazy: Ia,
  memo: Ma,
  startTransition: Fa,
  use: $a,
  useCallback: G,
  useContext: ft,
  useDebugValue: Wa,
  useDeferredValue: Va,
  useEffect: H,
  useId: Ha,
  useImperativeHandle: ja,
  useInsertionEffect: Ga,
  useLayoutEffect: Ft,
  useMemo: fe,
  useReducer: Tr,
  useRef: L,
  useState: I,
  useSyncExternalStore: Ua,
  useTransition: Ka,
  version: qa
}, Symbol.toStringTag, { value: "Module" }));
function Hn(e, t) {
  if (typeof e == "function")
    return e(t);
  e != null && (e.current = t);
}
function _r(...e) {
  return (t) => {
    let n = !1;
    const r = e.map((o) => {
      const a = Hn(o, t);
      return !n && typeof a == "function" && (n = !0), a;
    });
    if (n)
      return () => {
        for (let o = 0; o < r.length; o++) {
          const a = r[o];
          typeof a == "function" ? a() : Hn(e[o], null);
        }
      };
  };
}
function ee(...e) {
  return G(_r(...e), e);
}
var Ye = M((e, t) => {
  const { children: n, ...r } = e, o = Pe.toArray(n), a = o.find(Qa);
  if (a) {
    const i = a.props.children, s = o.map((c) => c === a ? Pe.count(i) > 1 ? Pe.only(null) : ct(i) ? i.props.children : null : c);
    return /* @__PURE__ */ u(un, { ...r, ref: t, children: ct(i) ? Ze(i, void 0, s) : null });
  }
  return /* @__PURE__ */ u(un, { ...r, ref: t, children: n });
});
Ye.displayName = "Slot";
var un = M((e, t) => {
  const { children: n, ...r } = e;
  if (ct(n)) {
    const o = ei(n), a = Ja(r, n.props);
    return n.type !== Dt && (a.ref = t ? _r(t, o) : o), Ze(n, a);
  }
  return Pe.count(n) > 1 ? Pe.only(null) : null;
});
un.displayName = "SlotClone";
var Za = ({ children: e }) => /* @__PURE__ */ u(Lt, { children: e });
function Qa(e) {
  return ct(e) && e.type === Za;
}
function Ja(e, t) {
  const n = { ...t };
  for (const r in t) {
    const o = e[r], a = t[r];
    /^on[A-Z]/.test(r) ? o && a ? n[r] = (...s) => {
      a(...s), o(...s);
    } : o && (n[r] = o) : r === "style" ? n[r] = { ...o, ...a } : r === "className" && (n[r] = [o, a].filter(Boolean).join(" "));
  }
  return { ...e, ...n };
}
function ei(e) {
  let t = Object.getOwnPropertyDescriptor(e.props, "ref")?.get, n = t && "isReactWarning" in t && t.isReactWarning;
  return n ? e.ref : (t = Object.getOwnPropertyDescriptor(e, "ref")?.get, n = t && "isReactWarning" in t && t.isReactWarning, n ? e.props.ref : e.props.ref || e.ref);
}
function Or(e) {
  var t, n, r = "";
  if (typeof e == "string" || typeof e == "number") r += e;
  else if (typeof e == "object") if (Array.isArray(e)) {
    var o = e.length;
    for (t = 0; t < o; t++) e[t] && (n = Or(e[t])) && (r && (r += " "), r += n);
  } else for (n in e) e[n] && (r && (r += " "), r += n);
  return r;
}
function Ir() {
  for (var e, t, n = 0, r = "", o = arguments.length; n < o; n++) (e = arguments[n]) && (t = Or(e)) && (r && (r += " "), r += t);
  return r;
}
const jn = (e) => typeof e == "boolean" ? `${e}` : e === 0 ? "0" : e, Gn = Ir, ti = (e, t) => (n) => {
  var r;
  if (t?.variants == null) return Gn(e, n?.class, n?.className);
  const { variants: o, defaultVariants: a } = t, i = Object.keys(o).map((l) => {
    const f = n?.[l], p = a?.[l];
    if (f === null) return null;
    const h = jn(f) || jn(p);
    return o[l][h];
  }), s = n && Object.entries(n).reduce((l, f) => {
    let [p, h] = f;
    return h === void 0 || (l[p] = h), l;
  }, {}), c = t == null || (r = t.compoundVariants) === null || r === void 0 ? void 0 : r.reduce((l, f) => {
    let { class: p, className: h, ...m } = f;
    return Object.entries(m).every((g) => {
      let [d, v] = g;
      return Array.isArray(v) ? v.includes({
        ...a,
        ...s
      }[d]) : {
        ...a,
        ...s
      }[d] === v;
    }) ? [
      ...l,
      p,
      h
    ] : l;
  }, []);
  return Gn(e, i, c, n?.class, n?.className);
}, En = "-", ni = (e) => {
  const t = oi(e), {
    conflictingClassGroups: n,
    conflictingClassGroupModifiers: r
  } = e;
  return {
    getClassGroupId: (i) => {
      const s = i.split(En);
      return s[0] === "" && s.length !== 1 && s.shift(), Mr(s, t) || ri(i);
    },
    getConflictingClassGroupIds: (i, s) => {
      const c = n[i] || [];
      return s && r[i] ? [...c, ...r[i]] : c;
    }
  };
}, Mr = (e, t) => {
  if (e.length === 0)
    return t.classGroupId;
  const n = e[0], r = t.nextPart.get(n), o = r ? Mr(e.slice(1), r) : void 0;
  if (o)
    return o;
  if (t.validators.length === 0)
    return;
  const a = e.join(En);
  return t.validators.find(({
    validator: i
  }) => i(a))?.classGroupId;
}, Un = /^\[(.+)\]$/, ri = (e) => {
  if (Un.test(e)) {
    const t = Un.exec(e)[1], n = t?.substring(0, t.indexOf(":"));
    if (n)
      return "arbitrary.." + n;
  }
}, oi = (e) => {
  const {
    theme: t,
    classGroups: n
  } = e, r = {
    nextPart: /* @__PURE__ */ new Map(),
    validators: []
  };
  for (const o in n)
    fn(n[o], r, o, t);
  return r;
}, fn = (e, t, n, r) => {
  e.forEach((o) => {
    if (typeof o == "string") {
      const a = o === "" ? t : Kn(t, o);
      a.classGroupId = n;
      return;
    }
    if (typeof o == "function") {
      if (ai(o)) {
        fn(o(r), t, n, r);
        return;
      }
      t.validators.push({
        validator: o,
        classGroupId: n
      });
      return;
    }
    Object.entries(o).forEach(([a, i]) => {
      fn(i, Kn(t, a), n, r);
    });
  });
}, Kn = (e, t) => {
  let n = e;
  return t.split(En).forEach((r) => {
    n.nextPart.has(r) || n.nextPart.set(r, {
      nextPart: /* @__PURE__ */ new Map(),
      validators: []
    }), n = n.nextPart.get(r);
  }), n;
}, ai = (e) => e.isThemeGetter, ii = (e) => {
  if (e < 1)
    return {
      get: () => {
      },
      set: () => {
      }
    };
  let t = 0, n = /* @__PURE__ */ new Map(), r = /* @__PURE__ */ new Map();
  const o = (a, i) => {
    n.set(a, i), t++, t > e && (t = 0, r = n, n = /* @__PURE__ */ new Map());
  };
  return {
    get(a) {
      let i = n.get(a);
      if (i !== void 0)
        return i;
      if ((i = r.get(a)) !== void 0)
        return o(a, i), i;
    },
    set(a, i) {
      n.has(a) ? n.set(a, i) : o(a, i);
    }
  };
}, pn = "!", mn = ":", si = mn.length, ci = (e) => {
  const {
    prefix: t,
    experimentalParseClassName: n
  } = e;
  let r = (o) => {
    const a = [];
    let i = 0, s = 0, c = 0, l;
    for (let g = 0; g < o.length; g++) {
      let d = o[g];
      if (i === 0 && s === 0) {
        if (d === mn) {
          a.push(o.slice(c, g)), c = g + si;
          continue;
        }
        if (d === "/") {
          l = g;
          continue;
        }
      }
      d === "[" ? i++ : d === "]" ? i-- : d === "(" ? s++ : d === ")" && s--;
    }
    const f = a.length === 0 ? o : o.substring(c), p = li(f), h = p !== f, m = l && l > c ? l - c : void 0;
    return {
      modifiers: a,
      hasImportantModifier: h,
      baseClassName: p,
      maybePostfixModifierPosition: m
    };
  };
  if (t) {
    const o = t + mn, a = r;
    r = (i) => i.startsWith(o) ? a(i.substring(o.length)) : {
      isExternal: !0,
      modifiers: [],
      hasImportantModifier: !1,
      baseClassName: i,
      maybePostfixModifierPosition: void 0
    };
  }
  if (n) {
    const o = r;
    r = (a) => n({
      className: a,
      parseClassName: o
    });
  }
  return r;
}, li = (e) => e.endsWith(pn) ? e.substring(0, e.length - 1) : e.startsWith(pn) ? e.substring(1) : e, di = (e) => {
  const t = Object.fromEntries(e.orderSensitiveModifiers.map((r) => [r, !0]));
  return (r) => {
    if (r.length <= 1)
      return r;
    const o = [];
    let a = [];
    return r.forEach((i) => {
      i[0] === "[" || t[i] ? (o.push(...a.sort(), i), a = []) : a.push(i);
    }), o.push(...a.sort()), o;
  };
}, ui = (e) => ({
  cache: ii(e.cacheSize),
  parseClassName: ci(e),
  sortModifiers: di(e),
  ...ni(e)
}), fi = /\s+/, pi = (e, t) => {
  const {
    parseClassName: n,
    getClassGroupId: r,
    getConflictingClassGroupIds: o,
    sortModifiers: a
  } = t, i = [], s = e.trim().split(fi);
  let c = "";
  for (let l = s.length - 1; l >= 0; l -= 1) {
    const f = s[l], {
      isExternal: p,
      modifiers: h,
      hasImportantModifier: m,
      baseClassName: g,
      maybePostfixModifierPosition: d
    } = n(f);
    if (p) {
      c = f + (c.length > 0 ? " " + c : c);
      continue;
    }
    let v = !!d, b = r(v ? g.substring(0, d) : g);
    if (!b) {
      if (!v) {
        c = f + (c.length > 0 ? " " + c : c);
        continue;
      }
      if (b = r(g), !b) {
        c = f + (c.length > 0 ? " " + c : c);
        continue;
      }
      v = !1;
    }
    const y = a(h).join(":"), w = m ? y + pn : y, N = w + b;
    if (i.includes(N))
      continue;
    i.push(N);
    const k = o(b, v);
    for (let _ = 0; _ < k.length; ++_) {
      const E = k[_];
      i.push(w + E);
    }
    c = f + (c.length > 0 ? " " + c : c);
  }
  return c;
};
function mi() {
  let e = 0, t, n, r = "";
  for (; e < arguments.length; )
    (t = arguments[e++]) && (n = Lr(t)) && (r && (r += " "), r += n);
  return r;
}
const Lr = (e) => {
  if (typeof e == "string")
    return e;
  let t, n = "";
  for (let r = 0; r < e.length; r++)
    e[r] && (t = Lr(e[r])) && (n && (n += " "), n += t);
  return n;
};
function hi(e, ...t) {
  let n, r, o, a = i;
  function i(c) {
    const l = t.reduce((f, p) => p(f), e());
    return n = ui(l), r = n.cache.get, o = n.cache.set, a = s, s(c);
  }
  function s(c) {
    const l = r(c);
    if (l)
      return l;
    const f = pi(c, n);
    return o(c, f), f;
  }
  return function() {
    return a(mi.apply(null, arguments));
  };
}
const re = (e) => {
  const t = (n) => n[e] || [];
  return t.isThemeGetter = !0, t;
}, Dr = /^\[(?:(\w[\w-]*):)?(.+)\]$/i, Fr = /^\((?:(\w[\w-]*):)?(.+)\)$/i, gi = /^\d+\/\d+$/, vi = /^(\d+(\.\d+)?)?(xs|sm|md|lg|xl)$/, bi = /\d+(%|px|r?em|[sdl]?v([hwib]|min|max)|pt|pc|in|cm|mm|cap|ch|ex|r?lh|cq(w|h|i|b|min|max))|\b(calc|min|max|clamp)\(.+\)|^0$/, yi = /^(rgba?|hsla?|hwb|(ok)?(lab|lch))\(.+\)$/, wi = /^(inset_)?-?((\d+)?\.?(\d+)[a-z]+|0)_-?((\d+)?\.?(\d+)[a-z]+|0)/, xi = /^(url|image|image-set|cross-fade|element|(repeating-)?(linear|radial|conic)-gradient)\(.+\)$/, He = (e) => gi.test(e), F = (e) => !!e && !Number.isNaN(Number(e)), Te = (e) => !!e && Number.isInteger(Number(e)), Qt = (e) => e.endsWith("%") && F(e.slice(0, -1)), Ee = (e) => vi.test(e), Si = () => !0, Ci = (e) => (
  // `colorFunctionRegex` check is necessary because color functions can have percentages in them which which would be incorrectly classified as lengths.
  // For example, `hsl(0 0% 0%)` would be classified as a length without this check.
  // I could also use lookbehind assertion in `lengthUnitRegex` but that isn't supported widely enough.
  bi.test(e) && !yi.test(e)
), zr = () => !1, Ni = (e) => wi.test(e), ki = (e) => xi.test(e), Ei = (e) => !R(e) && !T(e), Pi = (e) => Qe(e, Wr, zr), R = (e) => Dr.test(e), ze = (e) => Qe(e, Vr, Ci), Jt = (e) => Qe(e, Oi, F), qn = (e) => Qe(e, Br, zr), Ai = (e) => Qe(e, $r, ki), gt = (e) => Qe(e, Hr, Ni), T = (e) => Fr.test(e), ot = (e) => Je(e, Vr), Ri = (e) => Je(e, Ii), Yn = (e) => Je(e, Br), Ti = (e) => Je(e, Wr), _i = (e) => Je(e, $r), vt = (e) => Je(e, Hr, !0), Qe = (e, t, n) => {
  const r = Dr.exec(e);
  return r ? r[1] ? t(r[1]) : n(r[2]) : !1;
}, Je = (e, t, n = !1) => {
  const r = Fr.exec(e);
  return r ? r[1] ? t(r[1]) : n : !1;
}, Br = (e) => e === "position" || e === "percentage", $r = (e) => e === "image" || e === "url", Wr = (e) => e === "length" || e === "size" || e === "bg-size", Vr = (e) => e === "length", Oi = (e) => e === "number", Ii = (e) => e === "family-name", Hr = (e) => e === "shadow", Mi = () => {
  const e = re("color"), t = re("font"), n = re("text"), r = re("font-weight"), o = re("tracking"), a = re("leading"), i = re("breakpoint"), s = re("container"), c = re("spacing"), l = re("radius"), f = re("shadow"), p = re("inset-shadow"), h = re("text-shadow"), m = re("drop-shadow"), g = re("blur"), d = re("perspective"), v = re("aspect"), b = re("ease"), y = re("animate"), w = () => ["auto", "avoid", "all", "avoid-page", "page", "left", "right", "column"], N = () => [
    "center",
    "top",
    "bottom",
    "left",
    "right",
    "top-left",
    // Deprecated since Tailwind CSS v4.1.0, see https://github.com/tailwindlabs/tailwindcss/pull/17378
    "left-top",
    "top-right",
    // Deprecated since Tailwind CSS v4.1.0, see https://github.com/tailwindlabs/tailwindcss/pull/17378
    "right-top",
    "bottom-right",
    // Deprecated since Tailwind CSS v4.1.0, see https://github.com/tailwindlabs/tailwindcss/pull/17378
    "right-bottom",
    "bottom-left",
    // Deprecated since Tailwind CSS v4.1.0, see https://github.com/tailwindlabs/tailwindcss/pull/17378
    "left-bottom"
  ], k = () => [...N(), T, R], _ = () => ["auto", "hidden", "clip", "visible", "scroll"], E = () => ["auto", "contain", "none"], S = () => [T, R, c], x = () => [He, "full", "auto", ...S()], D = () => [Te, "none", "subgrid", T, R], W = () => ["auto", {
    span: ["full", Te, T, R]
  }, Te, T, R], z = () => [Te, "auto", T, R], V = () => ["auto", "min", "max", "fr", T, R], $ = () => ["start", "end", "center", "between", "around", "evenly", "stretch", "baseline", "center-safe", "end-safe"], j = () => ["start", "end", "center", "stretch", "center-safe", "end-safe"], O = () => ["auto", ...S()], B = () => [He, "auto", "full", "dvw", "dvh", "lvw", "lvh", "svw", "svh", "min", "max", "fit", ...S()], C = () => [e, T, R], q = () => [...N(), Yn, qn, {
    position: [T, R]
  }], ae = () => ["no-repeat", {
    repeat: ["", "x", "y", "space", "round"]
  }], ve = () => ["auto", "cover", "contain", Ti, Pi, {
    size: [T, R]
  }], ke = () => [Qt, ot, ze], te = () => [
    // Deprecated since Tailwind CSS v4.0.0
    "",
    "none",
    "full",
    l,
    T,
    R
  ], J = () => ["", F, ot, ze], pe = () => ["solid", "dashed", "dotted", "double"], be = () => ["normal", "multiply", "screen", "overlay", "darken", "lighten", "color-dodge", "color-burn", "hard-light", "soft-light", "difference", "exclusion", "hue", "saturation", "color", "luminosity"], A = () => [F, Qt, Yn, qn], Z = () => [
    // Deprecated since Tailwind CSS v4.0.0
    "",
    "none",
    g,
    T,
    R
  ], ne = () => ["none", F, T, R], U = () => ["none", F, T, R], Y = () => [F, T, R], Q = () => [He, "full", ...S()];
  return {
    cacheSize: 500,
    theme: {
      animate: ["spin", "ping", "pulse", "bounce"],
      aspect: ["video"],
      blur: [Ee],
      breakpoint: [Ee],
      color: [Si],
      container: [Ee],
      "drop-shadow": [Ee],
      ease: ["in", "out", "in-out"],
      font: [Ei],
      "font-weight": ["thin", "extralight", "light", "normal", "medium", "semibold", "bold", "extrabold", "black"],
      "inset-shadow": [Ee],
      leading: ["none", "tight", "snug", "normal", "relaxed", "loose"],
      perspective: ["dramatic", "near", "normal", "midrange", "distant", "none"],
      radius: [Ee],
      shadow: [Ee],
      spacing: ["px", F],
      text: [Ee],
      "text-shadow": [Ee],
      tracking: ["tighter", "tight", "normal", "wide", "wider", "widest"]
    },
    classGroups: {
      // --------------
      // --- Layout ---
      // --------------
      /**
       * Aspect Ratio
       * @see https://tailwindcss.com/docs/aspect-ratio
       */
      aspect: [{
        aspect: ["auto", "square", He, R, T, v]
      }],
      /**
       * Container
       * @see https://tailwindcss.com/docs/container
       * @deprecated since Tailwind CSS v4.0.0
       */
      container: ["container"],
      /**
       * Columns
       * @see https://tailwindcss.com/docs/columns
       */
      columns: [{
        columns: [F, R, T, s]
      }],
      /**
       * Break After
       * @see https://tailwindcss.com/docs/break-after
       */
      "break-after": [{
        "break-after": w()
      }],
      /**
       * Break Before
       * @see https://tailwindcss.com/docs/break-before
       */
      "break-before": [{
        "break-before": w()
      }],
      /**
       * Break Inside
       * @see https://tailwindcss.com/docs/break-inside
       */
      "break-inside": [{
        "break-inside": ["auto", "avoid", "avoid-page", "avoid-column"]
      }],
      /**
       * Box Decoration Break
       * @see https://tailwindcss.com/docs/box-decoration-break
       */
      "box-decoration": [{
        "box-decoration": ["slice", "clone"]
      }],
      /**
       * Box Sizing
       * @see https://tailwindcss.com/docs/box-sizing
       */
      box: [{
        box: ["border", "content"]
      }],
      /**
       * Display
       * @see https://tailwindcss.com/docs/display
       */
      display: ["block", "inline-block", "inline", "flex", "inline-flex", "table", "inline-table", "table-caption", "table-cell", "table-column", "table-column-group", "table-footer-group", "table-header-group", "table-row-group", "table-row", "flow-root", "grid", "inline-grid", "contents", "list-item", "hidden"],
      /**
       * Screen Reader Only
       * @see https://tailwindcss.com/docs/display#screen-reader-only
       */
      sr: ["sr-only", "not-sr-only"],
      /**
       * Floats
       * @see https://tailwindcss.com/docs/float
       */
      float: [{
        float: ["right", "left", "none", "start", "end"]
      }],
      /**
       * Clear
       * @see https://tailwindcss.com/docs/clear
       */
      clear: [{
        clear: ["left", "right", "both", "none", "start", "end"]
      }],
      /**
       * Isolation
       * @see https://tailwindcss.com/docs/isolation
       */
      isolation: ["isolate", "isolation-auto"],
      /**
       * Object Fit
       * @see https://tailwindcss.com/docs/object-fit
       */
      "object-fit": [{
        object: ["contain", "cover", "fill", "none", "scale-down"]
      }],
      /**
       * Object Position
       * @see https://tailwindcss.com/docs/object-position
       */
      "object-position": [{
        object: k()
      }],
      /**
       * Overflow
       * @see https://tailwindcss.com/docs/overflow
       */
      overflow: [{
        overflow: _()
      }],
      /**
       * Overflow X
       * @see https://tailwindcss.com/docs/overflow
       */
      "overflow-x": [{
        "overflow-x": _()
      }],
      /**
       * Overflow Y
       * @see https://tailwindcss.com/docs/overflow
       */
      "overflow-y": [{
        "overflow-y": _()
      }],
      /**
       * Overscroll Behavior
       * @see https://tailwindcss.com/docs/overscroll-behavior
       */
      overscroll: [{
        overscroll: E()
      }],
      /**
       * Overscroll Behavior X
       * @see https://tailwindcss.com/docs/overscroll-behavior
       */
      "overscroll-x": [{
        "overscroll-x": E()
      }],
      /**
       * Overscroll Behavior Y
       * @see https://tailwindcss.com/docs/overscroll-behavior
       */
      "overscroll-y": [{
        "overscroll-y": E()
      }],
      /**
       * Position
       * @see https://tailwindcss.com/docs/position
       */
      position: ["static", "fixed", "absolute", "relative", "sticky"],
      /**
       * Top / Right / Bottom / Left
       * @see https://tailwindcss.com/docs/top-right-bottom-left
       */
      inset: [{
        inset: x()
      }],
      /**
       * Right / Left
       * @see https://tailwindcss.com/docs/top-right-bottom-left
       */
      "inset-x": [{
        "inset-x": x()
      }],
      /**
       * Top / Bottom
       * @see https://tailwindcss.com/docs/top-right-bottom-left
       */
      "inset-y": [{
        "inset-y": x()
      }],
      /**
       * Start
       * @see https://tailwindcss.com/docs/top-right-bottom-left
       */
      start: [{
        start: x()
      }],
      /**
       * End
       * @see https://tailwindcss.com/docs/top-right-bottom-left
       */
      end: [{
        end: x()
      }],
      /**
       * Top
       * @see https://tailwindcss.com/docs/top-right-bottom-left
       */
      top: [{
        top: x()
      }],
      /**
       * Right
       * @see https://tailwindcss.com/docs/top-right-bottom-left
       */
      right: [{
        right: x()
      }],
      /**
       * Bottom
       * @see https://tailwindcss.com/docs/top-right-bottom-left
       */
      bottom: [{
        bottom: x()
      }],
      /**
       * Left
       * @see https://tailwindcss.com/docs/top-right-bottom-left
       */
      left: [{
        left: x()
      }],
      /**
       * Visibility
       * @see https://tailwindcss.com/docs/visibility
       */
      visibility: ["visible", "invisible", "collapse"],
      /**
       * Z-Index
       * @see https://tailwindcss.com/docs/z-index
       */
      z: [{
        z: [Te, "auto", T, R]
      }],
      // ------------------------
      // --- Flexbox and Grid ---
      // ------------------------
      /**
       * Flex Basis
       * @see https://tailwindcss.com/docs/flex-basis
       */
      basis: [{
        basis: [He, "full", "auto", s, ...S()]
      }],
      /**
       * Flex Direction
       * @see https://tailwindcss.com/docs/flex-direction
       */
      "flex-direction": [{
        flex: ["row", "row-reverse", "col", "col-reverse"]
      }],
      /**
       * Flex Wrap
       * @see https://tailwindcss.com/docs/flex-wrap
       */
      "flex-wrap": [{
        flex: ["nowrap", "wrap", "wrap-reverse"]
      }],
      /**
       * Flex
       * @see https://tailwindcss.com/docs/flex
       */
      flex: [{
        flex: [F, He, "auto", "initial", "none", R]
      }],
      /**
       * Flex Grow
       * @see https://tailwindcss.com/docs/flex-grow
       */
      grow: [{
        grow: ["", F, T, R]
      }],
      /**
       * Flex Shrink
       * @see https://tailwindcss.com/docs/flex-shrink
       */
      shrink: [{
        shrink: ["", F, T, R]
      }],
      /**
       * Order
       * @see https://tailwindcss.com/docs/order
       */
      order: [{
        order: [Te, "first", "last", "none", T, R]
      }],
      /**
       * Grid Template Columns
       * @see https://tailwindcss.com/docs/grid-template-columns
       */
      "grid-cols": [{
        "grid-cols": D()
      }],
      /**
       * Grid Column Start / End
       * @see https://tailwindcss.com/docs/grid-column
       */
      "col-start-end": [{
        col: W()
      }],
      /**
       * Grid Column Start
       * @see https://tailwindcss.com/docs/grid-column
       */
      "col-start": [{
        "col-start": z()
      }],
      /**
       * Grid Column End
       * @see https://tailwindcss.com/docs/grid-column
       */
      "col-end": [{
        "col-end": z()
      }],
      /**
       * Grid Template Rows
       * @see https://tailwindcss.com/docs/grid-template-rows
       */
      "grid-rows": [{
        "grid-rows": D()
      }],
      /**
       * Grid Row Start / End
       * @see https://tailwindcss.com/docs/grid-row
       */
      "row-start-end": [{
        row: W()
      }],
      /**
       * Grid Row Start
       * @see https://tailwindcss.com/docs/grid-row
       */
      "row-start": [{
        "row-start": z()
      }],
      /**
       * Grid Row End
       * @see https://tailwindcss.com/docs/grid-row
       */
      "row-end": [{
        "row-end": z()
      }],
      /**
       * Grid Auto Flow
       * @see https://tailwindcss.com/docs/grid-auto-flow
       */
      "grid-flow": [{
        "grid-flow": ["row", "col", "dense", "row-dense", "col-dense"]
      }],
      /**
       * Grid Auto Columns
       * @see https://tailwindcss.com/docs/grid-auto-columns
       */
      "auto-cols": [{
        "auto-cols": V()
      }],
      /**
       * Grid Auto Rows
       * @see https://tailwindcss.com/docs/grid-auto-rows
       */
      "auto-rows": [{
        "auto-rows": V()
      }],
      /**
       * Gap
       * @see https://tailwindcss.com/docs/gap
       */
      gap: [{
        gap: S()
      }],
      /**
       * Gap X
       * @see https://tailwindcss.com/docs/gap
       */
      "gap-x": [{
        "gap-x": S()
      }],
      /**
       * Gap Y
       * @see https://tailwindcss.com/docs/gap
       */
      "gap-y": [{
        "gap-y": S()
      }],
      /**
       * Justify Content
       * @see https://tailwindcss.com/docs/justify-content
       */
      "justify-content": [{
        justify: [...$(), "normal"]
      }],
      /**
       * Justify Items
       * @see https://tailwindcss.com/docs/justify-items
       */
      "justify-items": [{
        "justify-items": [...j(), "normal"]
      }],
      /**
       * Justify Self
       * @see https://tailwindcss.com/docs/justify-self
       */
      "justify-self": [{
        "justify-self": ["auto", ...j()]
      }],
      /**
       * Align Content
       * @see https://tailwindcss.com/docs/align-content
       */
      "align-content": [{
        content: ["normal", ...$()]
      }],
      /**
       * Align Items
       * @see https://tailwindcss.com/docs/align-items
       */
      "align-items": [{
        items: [...j(), {
          baseline: ["", "last"]
        }]
      }],
      /**
       * Align Self
       * @see https://tailwindcss.com/docs/align-self
       */
      "align-self": [{
        self: ["auto", ...j(), {
          baseline: ["", "last"]
        }]
      }],
      /**
       * Place Content
       * @see https://tailwindcss.com/docs/place-content
       */
      "place-content": [{
        "place-content": $()
      }],
      /**
       * Place Items
       * @see https://tailwindcss.com/docs/place-items
       */
      "place-items": [{
        "place-items": [...j(), "baseline"]
      }],
      /**
       * Place Self
       * @see https://tailwindcss.com/docs/place-self
       */
      "place-self": [{
        "place-self": ["auto", ...j()]
      }],
      // Spacing
      /**
       * Padding
       * @see https://tailwindcss.com/docs/padding
       */
      p: [{
        p: S()
      }],
      /**
       * Padding X
       * @see https://tailwindcss.com/docs/padding
       */
      px: [{
        px: S()
      }],
      /**
       * Padding Y
       * @see https://tailwindcss.com/docs/padding
       */
      py: [{
        py: S()
      }],
      /**
       * Padding Start
       * @see https://tailwindcss.com/docs/padding
       */
      ps: [{
        ps: S()
      }],
      /**
       * Padding End
       * @see https://tailwindcss.com/docs/padding
       */
      pe: [{
        pe: S()
      }],
      /**
       * Padding Top
       * @see https://tailwindcss.com/docs/padding
       */
      pt: [{
        pt: S()
      }],
      /**
       * Padding Right
       * @see https://tailwindcss.com/docs/padding
       */
      pr: [{
        pr: S()
      }],
      /**
       * Padding Bottom
       * @see https://tailwindcss.com/docs/padding
       */
      pb: [{
        pb: S()
      }],
      /**
       * Padding Left
       * @see https://tailwindcss.com/docs/padding
       */
      pl: [{
        pl: S()
      }],
      /**
       * Margin
       * @see https://tailwindcss.com/docs/margin
       */
      m: [{
        m: O()
      }],
      /**
       * Margin X
       * @see https://tailwindcss.com/docs/margin
       */
      mx: [{
        mx: O()
      }],
      /**
       * Margin Y
       * @see https://tailwindcss.com/docs/margin
       */
      my: [{
        my: O()
      }],
      /**
       * Margin Start
       * @see https://tailwindcss.com/docs/margin
       */
      ms: [{
        ms: O()
      }],
      /**
       * Margin End
       * @see https://tailwindcss.com/docs/margin
       */
      me: [{
        me: O()
      }],
      /**
       * Margin Top
       * @see https://tailwindcss.com/docs/margin
       */
      mt: [{
        mt: O()
      }],
      /**
       * Margin Right
       * @see https://tailwindcss.com/docs/margin
       */
      mr: [{
        mr: O()
      }],
      /**
       * Margin Bottom
       * @see https://tailwindcss.com/docs/margin
       */
      mb: [{
        mb: O()
      }],
      /**
       * Margin Left
       * @see https://tailwindcss.com/docs/margin
       */
      ml: [{
        ml: O()
      }],
      /**
       * Space Between X
       * @see https://tailwindcss.com/docs/margin#adding-space-between-children
       */
      "space-x": [{
        "space-x": S()
      }],
      /**
       * Space Between X Reverse
       * @see https://tailwindcss.com/docs/margin#adding-space-between-children
       */
      "space-x-reverse": ["space-x-reverse"],
      /**
       * Space Between Y
       * @see https://tailwindcss.com/docs/margin#adding-space-between-children
       */
      "space-y": [{
        "space-y": S()
      }],
      /**
       * Space Between Y Reverse
       * @see https://tailwindcss.com/docs/margin#adding-space-between-children
       */
      "space-y-reverse": ["space-y-reverse"],
      // --------------
      // --- Sizing ---
      // --------------
      /**
       * Size
       * @see https://tailwindcss.com/docs/width#setting-both-width-and-height
       */
      size: [{
        size: B()
      }],
      /**
       * Width
       * @see https://tailwindcss.com/docs/width
       */
      w: [{
        w: [s, "screen", ...B()]
      }],
      /**
       * Min-Width
       * @see https://tailwindcss.com/docs/min-width
       */
      "min-w": [{
        "min-w": [
          s,
          "screen",
          /** Deprecated. @see https://github.com/tailwindlabs/tailwindcss.com/issues/2027#issuecomment-2620152757 */
          "none",
          ...B()
        ]
      }],
      /**
       * Max-Width
       * @see https://tailwindcss.com/docs/max-width
       */
      "max-w": [{
        "max-w": [
          s,
          "screen",
          "none",
          /** Deprecated since Tailwind CSS v4.0.0. @see https://github.com/tailwindlabs/tailwindcss.com/issues/2027#issuecomment-2620152757 */
          "prose",
          /** Deprecated since Tailwind CSS v4.0.0. @see https://github.com/tailwindlabs/tailwindcss.com/issues/2027#issuecomment-2620152757 */
          {
            screen: [i]
          },
          ...B()
        ]
      }],
      /**
       * Height
       * @see https://tailwindcss.com/docs/height
       */
      h: [{
        h: ["screen", ...B()]
      }],
      /**
       * Min-Height
       * @see https://tailwindcss.com/docs/min-height
       */
      "min-h": [{
        "min-h": ["screen", "none", ...B()]
      }],
      /**
       * Max-Height
       * @see https://tailwindcss.com/docs/max-height
       */
      "max-h": [{
        "max-h": ["screen", ...B()]
      }],
      // ------------------
      // --- Typography ---
      // ------------------
      /**
       * Font Size
       * @see https://tailwindcss.com/docs/font-size
       */
      "font-size": [{
        text: ["base", n, ot, ze]
      }],
      /**
       * Font Smoothing
       * @see https://tailwindcss.com/docs/font-smoothing
       */
      "font-smoothing": ["antialiased", "subpixel-antialiased"],
      /**
       * Font Style
       * @see https://tailwindcss.com/docs/font-style
       */
      "font-style": ["italic", "not-italic"],
      /**
       * Font Weight
       * @see https://tailwindcss.com/docs/font-weight
       */
      "font-weight": [{
        font: [r, T, Jt]
      }],
      /**
       * Font Stretch
       * @see https://tailwindcss.com/docs/font-stretch
       */
      "font-stretch": [{
        "font-stretch": ["ultra-condensed", "extra-condensed", "condensed", "semi-condensed", "normal", "semi-expanded", "expanded", "extra-expanded", "ultra-expanded", Qt, R]
      }],
      /**
       * Font Family
       * @see https://tailwindcss.com/docs/font-family
       */
      "font-family": [{
        font: [Ri, R, t]
      }],
      /**
       * Font Variant Numeric
       * @see https://tailwindcss.com/docs/font-variant-numeric
       */
      "fvn-normal": ["normal-nums"],
      /**
       * Font Variant Numeric
       * @see https://tailwindcss.com/docs/font-variant-numeric
       */
      "fvn-ordinal": ["ordinal"],
      /**
       * Font Variant Numeric
       * @see https://tailwindcss.com/docs/font-variant-numeric
       */
      "fvn-slashed-zero": ["slashed-zero"],
      /**
       * Font Variant Numeric
       * @see https://tailwindcss.com/docs/font-variant-numeric
       */
      "fvn-figure": ["lining-nums", "oldstyle-nums"],
      /**
       * Font Variant Numeric
       * @see https://tailwindcss.com/docs/font-variant-numeric
       */
      "fvn-spacing": ["proportional-nums", "tabular-nums"],
      /**
       * Font Variant Numeric
       * @see https://tailwindcss.com/docs/font-variant-numeric
       */
      "fvn-fraction": ["diagonal-fractions", "stacked-fractions"],
      /**
       * Letter Spacing
       * @see https://tailwindcss.com/docs/letter-spacing
       */
      tracking: [{
        tracking: [o, T, R]
      }],
      /**
       * Line Clamp
       * @see https://tailwindcss.com/docs/line-clamp
       */
      "line-clamp": [{
        "line-clamp": [F, "none", T, Jt]
      }],
      /**
       * Line Height
       * @see https://tailwindcss.com/docs/line-height
       */
      leading: [{
        leading: [
          /** Deprecated since Tailwind CSS v4.0.0. @see https://github.com/tailwindlabs/tailwindcss.com/issues/2027#issuecomment-2620152757 */
          a,
          ...S()
        ]
      }],
      /**
       * List Style Image
       * @see https://tailwindcss.com/docs/list-style-image
       */
      "list-image": [{
        "list-image": ["none", T, R]
      }],
      /**
       * List Style Position
       * @see https://tailwindcss.com/docs/list-style-position
       */
      "list-style-position": [{
        list: ["inside", "outside"]
      }],
      /**
       * List Style Type
       * @see https://tailwindcss.com/docs/list-style-type
       */
      "list-style-type": [{
        list: ["disc", "decimal", "none", T, R]
      }],
      /**
       * Text Alignment
       * @see https://tailwindcss.com/docs/text-align
       */
      "text-alignment": [{
        text: ["left", "center", "right", "justify", "start", "end"]
      }],
      /**
       * Placeholder Color
       * @deprecated since Tailwind CSS v3.0.0
       * @see https://v3.tailwindcss.com/docs/placeholder-color
       */
      "placeholder-color": [{
        placeholder: C()
      }],
      /**
       * Text Color
       * @see https://tailwindcss.com/docs/text-color
       */
      "text-color": [{
        text: C()
      }],
      /**
       * Text Decoration
       * @see https://tailwindcss.com/docs/text-decoration
       */
      "text-decoration": ["underline", "overline", "line-through", "no-underline"],
      /**
       * Text Decoration Style
       * @see https://tailwindcss.com/docs/text-decoration-style
       */
      "text-decoration-style": [{
        decoration: [...pe(), "wavy"]
      }],
      /**
       * Text Decoration Thickness
       * @see https://tailwindcss.com/docs/text-decoration-thickness
       */
      "text-decoration-thickness": [{
        decoration: [F, "from-font", "auto", T, ze]
      }],
      /**
       * Text Decoration Color
       * @see https://tailwindcss.com/docs/text-decoration-color
       */
      "text-decoration-color": [{
        decoration: C()
      }],
      /**
       * Text Underline Offset
       * @see https://tailwindcss.com/docs/text-underline-offset
       */
      "underline-offset": [{
        "underline-offset": [F, "auto", T, R]
      }],
      /**
       * Text Transform
       * @see https://tailwindcss.com/docs/text-transform
       */
      "text-transform": ["uppercase", "lowercase", "capitalize", "normal-case"],
      /**
       * Text Overflow
       * @see https://tailwindcss.com/docs/text-overflow
       */
      "text-overflow": ["truncate", "text-ellipsis", "text-clip"],
      /**
       * Text Wrap
       * @see https://tailwindcss.com/docs/text-wrap
       */
      "text-wrap": [{
        text: ["wrap", "nowrap", "balance", "pretty"]
      }],
      /**
       * Text Indent
       * @see https://tailwindcss.com/docs/text-indent
       */
      indent: [{
        indent: S()
      }],
      /**
       * Vertical Alignment
       * @see https://tailwindcss.com/docs/vertical-align
       */
      "vertical-align": [{
        align: ["baseline", "top", "middle", "bottom", "text-top", "text-bottom", "sub", "super", T, R]
      }],
      /**
       * Whitespace
       * @see https://tailwindcss.com/docs/whitespace
       */
      whitespace: [{
        whitespace: ["normal", "nowrap", "pre", "pre-line", "pre-wrap", "break-spaces"]
      }],
      /**
       * Word Break
       * @see https://tailwindcss.com/docs/word-break
       */
      break: [{
        break: ["normal", "words", "all", "keep"]
      }],
      /**
       * Overflow Wrap
       * @see https://tailwindcss.com/docs/overflow-wrap
       */
      wrap: [{
        wrap: ["break-word", "anywhere", "normal"]
      }],
      /**
       * Hyphens
       * @see https://tailwindcss.com/docs/hyphens
       */
      hyphens: [{
        hyphens: ["none", "manual", "auto"]
      }],
      /**
       * Content
       * @see https://tailwindcss.com/docs/content
       */
      content: [{
        content: ["none", T, R]
      }],
      // -------------------
      // --- Backgrounds ---
      // -------------------
      /**
       * Background Attachment
       * @see https://tailwindcss.com/docs/background-attachment
       */
      "bg-attachment": [{
        bg: ["fixed", "local", "scroll"]
      }],
      /**
       * Background Clip
       * @see https://tailwindcss.com/docs/background-clip
       */
      "bg-clip": [{
        "bg-clip": ["border", "padding", "content", "text"]
      }],
      /**
       * Background Origin
       * @see https://tailwindcss.com/docs/background-origin
       */
      "bg-origin": [{
        "bg-origin": ["border", "padding", "content"]
      }],
      /**
       * Background Position
       * @see https://tailwindcss.com/docs/background-position
       */
      "bg-position": [{
        bg: q()
      }],
      /**
       * Background Repeat
       * @see https://tailwindcss.com/docs/background-repeat
       */
      "bg-repeat": [{
        bg: ae()
      }],
      /**
       * Background Size
       * @see https://tailwindcss.com/docs/background-size
       */
      "bg-size": [{
        bg: ve()
      }],
      /**
       * Background Image
       * @see https://tailwindcss.com/docs/background-image
       */
      "bg-image": [{
        bg: ["none", {
          linear: [{
            to: ["t", "tr", "r", "br", "b", "bl", "l", "tl"]
          }, Te, T, R],
          radial: ["", T, R],
          conic: [Te, T, R]
        }, _i, Ai]
      }],
      /**
       * Background Color
       * @see https://tailwindcss.com/docs/background-color
       */
      "bg-color": [{
        bg: C()
      }],
      /**
       * Gradient Color Stops From Position
       * @see https://tailwindcss.com/docs/gradient-color-stops
       */
      "gradient-from-pos": [{
        from: ke()
      }],
      /**
       * Gradient Color Stops Via Position
       * @see https://tailwindcss.com/docs/gradient-color-stops
       */
      "gradient-via-pos": [{
        via: ke()
      }],
      /**
       * Gradient Color Stops To Position
       * @see https://tailwindcss.com/docs/gradient-color-stops
       */
      "gradient-to-pos": [{
        to: ke()
      }],
      /**
       * Gradient Color Stops From
       * @see https://tailwindcss.com/docs/gradient-color-stops
       */
      "gradient-from": [{
        from: C()
      }],
      /**
       * Gradient Color Stops Via
       * @see https://tailwindcss.com/docs/gradient-color-stops
       */
      "gradient-via": [{
        via: C()
      }],
      /**
       * Gradient Color Stops To
       * @see https://tailwindcss.com/docs/gradient-color-stops
       */
      "gradient-to": [{
        to: C()
      }],
      // ---------------
      // --- Borders ---
      // ---------------
      /**
       * Border Radius
       * @see https://tailwindcss.com/docs/border-radius
       */
      rounded: [{
        rounded: te()
      }],
      /**
       * Border Radius Start
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-s": [{
        "rounded-s": te()
      }],
      /**
       * Border Radius End
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-e": [{
        "rounded-e": te()
      }],
      /**
       * Border Radius Top
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-t": [{
        "rounded-t": te()
      }],
      /**
       * Border Radius Right
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-r": [{
        "rounded-r": te()
      }],
      /**
       * Border Radius Bottom
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-b": [{
        "rounded-b": te()
      }],
      /**
       * Border Radius Left
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-l": [{
        "rounded-l": te()
      }],
      /**
       * Border Radius Start Start
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-ss": [{
        "rounded-ss": te()
      }],
      /**
       * Border Radius Start End
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-se": [{
        "rounded-se": te()
      }],
      /**
       * Border Radius End End
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-ee": [{
        "rounded-ee": te()
      }],
      /**
       * Border Radius End Start
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-es": [{
        "rounded-es": te()
      }],
      /**
       * Border Radius Top Left
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-tl": [{
        "rounded-tl": te()
      }],
      /**
       * Border Radius Top Right
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-tr": [{
        "rounded-tr": te()
      }],
      /**
       * Border Radius Bottom Right
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-br": [{
        "rounded-br": te()
      }],
      /**
       * Border Radius Bottom Left
       * @see https://tailwindcss.com/docs/border-radius
       */
      "rounded-bl": [{
        "rounded-bl": te()
      }],
      /**
       * Border Width
       * @see https://tailwindcss.com/docs/border-width
       */
      "border-w": [{
        border: J()
      }],
      /**
       * Border Width X
       * @see https://tailwindcss.com/docs/border-width
       */
      "border-w-x": [{
        "border-x": J()
      }],
      /**
       * Border Width Y
       * @see https://tailwindcss.com/docs/border-width
       */
      "border-w-y": [{
        "border-y": J()
      }],
      /**
       * Border Width Start
       * @see https://tailwindcss.com/docs/border-width
       */
      "border-w-s": [{
        "border-s": J()
      }],
      /**
       * Border Width End
       * @see https://tailwindcss.com/docs/border-width
       */
      "border-w-e": [{
        "border-e": J()
      }],
      /**
       * Border Width Top
       * @see https://tailwindcss.com/docs/border-width
       */
      "border-w-t": [{
        "border-t": J()
      }],
      /**
       * Border Width Right
       * @see https://tailwindcss.com/docs/border-width
       */
      "border-w-r": [{
        "border-r": J()
      }],
      /**
       * Border Width Bottom
       * @see https://tailwindcss.com/docs/border-width
       */
      "border-w-b": [{
        "border-b": J()
      }],
      /**
       * Border Width Left
       * @see https://tailwindcss.com/docs/border-width
       */
      "border-w-l": [{
        "border-l": J()
      }],
      /**
       * Divide Width X
       * @see https://tailwindcss.com/docs/border-width#between-children
       */
      "divide-x": [{
        "divide-x": J()
      }],
      /**
       * Divide Width X Reverse
       * @see https://tailwindcss.com/docs/border-width#between-children
       */
      "divide-x-reverse": ["divide-x-reverse"],
      /**
       * Divide Width Y
       * @see https://tailwindcss.com/docs/border-width#between-children
       */
      "divide-y": [{
        "divide-y": J()
      }],
      /**
       * Divide Width Y Reverse
       * @see https://tailwindcss.com/docs/border-width#between-children
       */
      "divide-y-reverse": ["divide-y-reverse"],
      /**
       * Border Style
       * @see https://tailwindcss.com/docs/border-style
       */
      "border-style": [{
        border: [...pe(), "hidden", "none"]
      }],
      /**
       * Divide Style
       * @see https://tailwindcss.com/docs/border-style#setting-the-divider-style
       */
      "divide-style": [{
        divide: [...pe(), "hidden", "none"]
      }],
      /**
       * Border Color
       * @see https://tailwindcss.com/docs/border-color
       */
      "border-color": [{
        border: C()
      }],
      /**
       * Border Color X
       * @see https://tailwindcss.com/docs/border-color
       */
      "border-color-x": [{
        "border-x": C()
      }],
      /**
       * Border Color Y
       * @see https://tailwindcss.com/docs/border-color
       */
      "border-color-y": [{
        "border-y": C()
      }],
      /**
       * Border Color S
       * @see https://tailwindcss.com/docs/border-color
       */
      "border-color-s": [{
        "border-s": C()
      }],
      /**
       * Border Color E
       * @see https://tailwindcss.com/docs/border-color
       */
      "border-color-e": [{
        "border-e": C()
      }],
      /**
       * Border Color Top
       * @see https://tailwindcss.com/docs/border-color
       */
      "border-color-t": [{
        "border-t": C()
      }],
      /**
       * Border Color Right
       * @see https://tailwindcss.com/docs/border-color
       */
      "border-color-r": [{
        "border-r": C()
      }],
      /**
       * Border Color Bottom
       * @see https://tailwindcss.com/docs/border-color
       */
      "border-color-b": [{
        "border-b": C()
      }],
      /**
       * Border Color Left
       * @see https://tailwindcss.com/docs/border-color
       */
      "border-color-l": [{
        "border-l": C()
      }],
      /**
       * Divide Color
       * @see https://tailwindcss.com/docs/divide-color
       */
      "divide-color": [{
        divide: C()
      }],
      /**
       * Outline Style
       * @see https://tailwindcss.com/docs/outline-style
       */
      "outline-style": [{
        outline: [...pe(), "none", "hidden"]
      }],
      /**
       * Outline Offset
       * @see https://tailwindcss.com/docs/outline-offset
       */
      "outline-offset": [{
        "outline-offset": [F, T, R]
      }],
      /**
       * Outline Width
       * @see https://tailwindcss.com/docs/outline-width
       */
      "outline-w": [{
        outline: ["", F, ot, ze]
      }],
      /**
       * Outline Color
       * @see https://tailwindcss.com/docs/outline-color
       */
      "outline-color": [{
        outline: C()
      }],
      // ---------------
      // --- Effects ---
      // ---------------
      /**
       * Box Shadow
       * @see https://tailwindcss.com/docs/box-shadow
       */
      shadow: [{
        shadow: [
          // Deprecated since Tailwind CSS v4.0.0
          "",
          "none",
          f,
          vt,
          gt
        ]
      }],
      /**
       * Box Shadow Color
       * @see https://tailwindcss.com/docs/box-shadow#setting-the-shadow-color
       */
      "shadow-color": [{
        shadow: C()
      }],
      /**
       * Inset Box Shadow
       * @see https://tailwindcss.com/docs/box-shadow#adding-an-inset-shadow
       */
      "inset-shadow": [{
        "inset-shadow": ["none", p, vt, gt]
      }],
      /**
       * Inset Box Shadow Color
       * @see https://tailwindcss.com/docs/box-shadow#setting-the-inset-shadow-color
       */
      "inset-shadow-color": [{
        "inset-shadow": C()
      }],
      /**
       * Ring Width
       * @see https://tailwindcss.com/docs/box-shadow#adding-a-ring
       */
      "ring-w": [{
        ring: J()
      }],
      /**
       * Ring Width Inset
       * @see https://v3.tailwindcss.com/docs/ring-width#inset-rings
       * @deprecated since Tailwind CSS v4.0.0
       * @see https://github.com/tailwindlabs/tailwindcss/blob/v4.0.0/packages/tailwindcss/src/utilities.ts#L4158
       */
      "ring-w-inset": ["ring-inset"],
      /**
       * Ring Color
       * @see https://tailwindcss.com/docs/box-shadow#setting-the-ring-color
       */
      "ring-color": [{
        ring: C()
      }],
      /**
       * Ring Offset Width
       * @see https://v3.tailwindcss.com/docs/ring-offset-width
       * @deprecated since Tailwind CSS v4.0.0
       * @see https://github.com/tailwindlabs/tailwindcss/blob/v4.0.0/packages/tailwindcss/src/utilities.ts#L4158
       */
      "ring-offset-w": [{
        "ring-offset": [F, ze]
      }],
      /**
       * Ring Offset Color
       * @see https://v3.tailwindcss.com/docs/ring-offset-color
       * @deprecated since Tailwind CSS v4.0.0
       * @see https://github.com/tailwindlabs/tailwindcss/blob/v4.0.0/packages/tailwindcss/src/utilities.ts#L4158
       */
      "ring-offset-color": [{
        "ring-offset": C()
      }],
      /**
       * Inset Ring Width
       * @see https://tailwindcss.com/docs/box-shadow#adding-an-inset-ring
       */
      "inset-ring-w": [{
        "inset-ring": J()
      }],
      /**
       * Inset Ring Color
       * @see https://tailwindcss.com/docs/box-shadow#setting-the-inset-ring-color
       */
      "inset-ring-color": [{
        "inset-ring": C()
      }],
      /**
       * Text Shadow
       * @see https://tailwindcss.com/docs/text-shadow
       */
      "text-shadow": [{
        "text-shadow": ["none", h, vt, gt]
      }],
      /**
       * Text Shadow Color
       * @see https://tailwindcss.com/docs/text-shadow#setting-the-shadow-color
       */
      "text-shadow-color": [{
        "text-shadow": C()
      }],
      /**
       * Opacity
       * @see https://tailwindcss.com/docs/opacity
       */
      opacity: [{
        opacity: [F, T, R]
      }],
      /**
       * Mix Blend Mode
       * @see https://tailwindcss.com/docs/mix-blend-mode
       */
      "mix-blend": [{
        "mix-blend": [...be(), "plus-darker", "plus-lighter"]
      }],
      /**
       * Background Blend Mode
       * @see https://tailwindcss.com/docs/background-blend-mode
       */
      "bg-blend": [{
        "bg-blend": be()
      }],
      /**
       * Mask Clip
       * @see https://tailwindcss.com/docs/mask-clip
       */
      "mask-clip": [{
        "mask-clip": ["border", "padding", "content", "fill", "stroke", "view"]
      }, "mask-no-clip"],
      /**
       * Mask Composite
       * @see https://tailwindcss.com/docs/mask-composite
       */
      "mask-composite": [{
        mask: ["add", "subtract", "intersect", "exclude"]
      }],
      /**
       * Mask Image
       * @see https://tailwindcss.com/docs/mask-image
       */
      "mask-image-linear-pos": [{
        "mask-linear": [F]
      }],
      "mask-image-linear-from-pos": [{
        "mask-linear-from": A()
      }],
      "mask-image-linear-to-pos": [{
        "mask-linear-to": A()
      }],
      "mask-image-linear-from-color": [{
        "mask-linear-from": C()
      }],
      "mask-image-linear-to-color": [{
        "mask-linear-to": C()
      }],
      "mask-image-t-from-pos": [{
        "mask-t-from": A()
      }],
      "mask-image-t-to-pos": [{
        "mask-t-to": A()
      }],
      "mask-image-t-from-color": [{
        "mask-t-from": C()
      }],
      "mask-image-t-to-color": [{
        "mask-t-to": C()
      }],
      "mask-image-r-from-pos": [{
        "mask-r-from": A()
      }],
      "mask-image-r-to-pos": [{
        "mask-r-to": A()
      }],
      "mask-image-r-from-color": [{
        "mask-r-from": C()
      }],
      "mask-image-r-to-color": [{
        "mask-r-to": C()
      }],
      "mask-image-b-from-pos": [{
        "mask-b-from": A()
      }],
      "mask-image-b-to-pos": [{
        "mask-b-to": A()
      }],
      "mask-image-b-from-color": [{
        "mask-b-from": C()
      }],
      "mask-image-b-to-color": [{
        "mask-b-to": C()
      }],
      "mask-image-l-from-pos": [{
        "mask-l-from": A()
      }],
      "mask-image-l-to-pos": [{
        "mask-l-to": A()
      }],
      "mask-image-l-from-color": [{
        "mask-l-from": C()
      }],
      "mask-image-l-to-color": [{
        "mask-l-to": C()
      }],
      "mask-image-x-from-pos": [{
        "mask-x-from": A()
      }],
      "mask-image-x-to-pos": [{
        "mask-x-to": A()
      }],
      "mask-image-x-from-color": [{
        "mask-x-from": C()
      }],
      "mask-image-x-to-color": [{
        "mask-x-to": C()
      }],
      "mask-image-y-from-pos": [{
        "mask-y-from": A()
      }],
      "mask-image-y-to-pos": [{
        "mask-y-to": A()
      }],
      "mask-image-y-from-color": [{
        "mask-y-from": C()
      }],
      "mask-image-y-to-color": [{
        "mask-y-to": C()
      }],
      "mask-image-radial": [{
        "mask-radial": [T, R]
      }],
      "mask-image-radial-from-pos": [{
        "mask-radial-from": A()
      }],
      "mask-image-radial-to-pos": [{
        "mask-radial-to": A()
      }],
      "mask-image-radial-from-color": [{
        "mask-radial-from": C()
      }],
      "mask-image-radial-to-color": [{
        "mask-radial-to": C()
      }],
      "mask-image-radial-shape": [{
        "mask-radial": ["circle", "ellipse"]
      }],
      "mask-image-radial-size": [{
        "mask-radial": [{
          closest: ["side", "corner"],
          farthest: ["side", "corner"]
        }]
      }],
      "mask-image-radial-pos": [{
        "mask-radial-at": N()
      }],
      "mask-image-conic-pos": [{
        "mask-conic": [F]
      }],
      "mask-image-conic-from-pos": [{
        "mask-conic-from": A()
      }],
      "mask-image-conic-to-pos": [{
        "mask-conic-to": A()
      }],
      "mask-image-conic-from-color": [{
        "mask-conic-from": C()
      }],
      "mask-image-conic-to-color": [{
        "mask-conic-to": C()
      }],
      /**
       * Mask Mode
       * @see https://tailwindcss.com/docs/mask-mode
       */
      "mask-mode": [{
        mask: ["alpha", "luminance", "match"]
      }],
      /**
       * Mask Origin
       * @see https://tailwindcss.com/docs/mask-origin
       */
      "mask-origin": [{
        "mask-origin": ["border", "padding", "content", "fill", "stroke", "view"]
      }],
      /**
       * Mask Position
       * @see https://tailwindcss.com/docs/mask-position
       */
      "mask-position": [{
        mask: q()
      }],
      /**
       * Mask Repeat
       * @see https://tailwindcss.com/docs/mask-repeat
       */
      "mask-repeat": [{
        mask: ae()
      }],
      /**
       * Mask Size
       * @see https://tailwindcss.com/docs/mask-size
       */
      "mask-size": [{
        mask: ve()
      }],
      /**
       * Mask Type
       * @see https://tailwindcss.com/docs/mask-type
       */
      "mask-type": [{
        "mask-type": ["alpha", "luminance"]
      }],
      /**
       * Mask Image
       * @see https://tailwindcss.com/docs/mask-image
       */
      "mask-image": [{
        mask: ["none", T, R]
      }],
      // ---------------
      // --- Filters ---
      // ---------------
      /**
       * Filter
       * @see https://tailwindcss.com/docs/filter
       */
      filter: [{
        filter: [
          // Deprecated since Tailwind CSS v3.0.0
          "",
          "none",
          T,
          R
        ]
      }],
      /**
       * Blur
       * @see https://tailwindcss.com/docs/blur
       */
      blur: [{
        blur: Z()
      }],
      /**
       * Brightness
       * @see https://tailwindcss.com/docs/brightness
       */
      brightness: [{
        brightness: [F, T, R]
      }],
      /**
       * Contrast
       * @see https://tailwindcss.com/docs/contrast
       */
      contrast: [{
        contrast: [F, T, R]
      }],
      /**
       * Drop Shadow
       * @see https://tailwindcss.com/docs/drop-shadow
       */
      "drop-shadow": [{
        "drop-shadow": [
          // Deprecated since Tailwind CSS v4.0.0
          "",
          "none",
          m,
          vt,
          gt
        ]
      }],
      /**
       * Drop Shadow Color
       * @see https://tailwindcss.com/docs/filter-drop-shadow#setting-the-shadow-color
       */
      "drop-shadow-color": [{
        "drop-shadow": C()
      }],
      /**
       * Grayscale
       * @see https://tailwindcss.com/docs/grayscale
       */
      grayscale: [{
        grayscale: ["", F, T, R]
      }],
      /**
       * Hue Rotate
       * @see https://tailwindcss.com/docs/hue-rotate
       */
      "hue-rotate": [{
        "hue-rotate": [F, T, R]
      }],
      /**
       * Invert
       * @see https://tailwindcss.com/docs/invert
       */
      invert: [{
        invert: ["", F, T, R]
      }],
      /**
       * Saturate
       * @see https://tailwindcss.com/docs/saturate
       */
      saturate: [{
        saturate: [F, T, R]
      }],
      /**
       * Sepia
       * @see https://tailwindcss.com/docs/sepia
       */
      sepia: [{
        sepia: ["", F, T, R]
      }],
      /**
       * Backdrop Filter
       * @see https://tailwindcss.com/docs/backdrop-filter
       */
      "backdrop-filter": [{
        "backdrop-filter": [
          // Deprecated since Tailwind CSS v3.0.0
          "",
          "none",
          T,
          R
        ]
      }],
      /**
       * Backdrop Blur
       * @see https://tailwindcss.com/docs/backdrop-blur
       */
      "backdrop-blur": [{
        "backdrop-blur": Z()
      }],
      /**
       * Backdrop Brightness
       * @see https://tailwindcss.com/docs/backdrop-brightness
       */
      "backdrop-brightness": [{
        "backdrop-brightness": [F, T, R]
      }],
      /**
       * Backdrop Contrast
       * @see https://tailwindcss.com/docs/backdrop-contrast
       */
      "backdrop-contrast": [{
        "backdrop-contrast": [F, T, R]
      }],
      /**
       * Backdrop Grayscale
       * @see https://tailwindcss.com/docs/backdrop-grayscale
       */
      "backdrop-grayscale": [{
        "backdrop-grayscale": ["", F, T, R]
      }],
      /**
       * Backdrop Hue Rotate
       * @see https://tailwindcss.com/docs/backdrop-hue-rotate
       */
      "backdrop-hue-rotate": [{
        "backdrop-hue-rotate": [F, T, R]
      }],
      /**
       * Backdrop Invert
       * @see https://tailwindcss.com/docs/backdrop-invert
       */
      "backdrop-invert": [{
        "backdrop-invert": ["", F, T, R]
      }],
      /**
       * Backdrop Opacity
       * @see https://tailwindcss.com/docs/backdrop-opacity
       */
      "backdrop-opacity": [{
        "backdrop-opacity": [F, T, R]
      }],
      /**
       * Backdrop Saturate
       * @see https://tailwindcss.com/docs/backdrop-saturate
       */
      "backdrop-saturate": [{
        "backdrop-saturate": [F, T, R]
      }],
      /**
       * Backdrop Sepia
       * @see https://tailwindcss.com/docs/backdrop-sepia
       */
      "backdrop-sepia": [{
        "backdrop-sepia": ["", F, T, R]
      }],
      // --------------
      // --- Tables ---
      // --------------
      /**
       * Border Collapse
       * @see https://tailwindcss.com/docs/border-collapse
       */
      "border-collapse": [{
        border: ["collapse", "separate"]
      }],
      /**
       * Border Spacing
       * @see https://tailwindcss.com/docs/border-spacing
       */
      "border-spacing": [{
        "border-spacing": S()
      }],
      /**
       * Border Spacing X
       * @see https://tailwindcss.com/docs/border-spacing
       */
      "border-spacing-x": [{
        "border-spacing-x": S()
      }],
      /**
       * Border Spacing Y
       * @see https://tailwindcss.com/docs/border-spacing
       */
      "border-spacing-y": [{
        "border-spacing-y": S()
      }],
      /**
       * Table Layout
       * @see https://tailwindcss.com/docs/table-layout
       */
      "table-layout": [{
        table: ["auto", "fixed"]
      }],
      /**
       * Caption Side
       * @see https://tailwindcss.com/docs/caption-side
       */
      caption: [{
        caption: ["top", "bottom"]
      }],
      // ---------------------------------
      // --- Transitions and Animation ---
      // ---------------------------------
      /**
       * Transition Property
       * @see https://tailwindcss.com/docs/transition-property
       */
      transition: [{
        transition: ["", "all", "colors", "opacity", "shadow", "transform", "none", T, R]
      }],
      /**
       * Transition Behavior
       * @see https://tailwindcss.com/docs/transition-behavior
       */
      "transition-behavior": [{
        transition: ["normal", "discrete"]
      }],
      /**
       * Transition Duration
       * @see https://tailwindcss.com/docs/transition-duration
       */
      duration: [{
        duration: [F, "initial", T, R]
      }],
      /**
       * Transition Timing Function
       * @see https://tailwindcss.com/docs/transition-timing-function
       */
      ease: [{
        ease: ["linear", "initial", b, T, R]
      }],
      /**
       * Transition Delay
       * @see https://tailwindcss.com/docs/transition-delay
       */
      delay: [{
        delay: [F, T, R]
      }],
      /**
       * Animation
       * @see https://tailwindcss.com/docs/animation
       */
      animate: [{
        animate: ["none", y, T, R]
      }],
      // ------------------
      // --- Transforms ---
      // ------------------
      /**
       * Backface Visibility
       * @see https://tailwindcss.com/docs/backface-visibility
       */
      backface: [{
        backface: ["hidden", "visible"]
      }],
      /**
       * Perspective
       * @see https://tailwindcss.com/docs/perspective
       */
      perspective: [{
        perspective: [d, T, R]
      }],
      /**
       * Perspective Origin
       * @see https://tailwindcss.com/docs/perspective-origin
       */
      "perspective-origin": [{
        "perspective-origin": k()
      }],
      /**
       * Rotate
       * @see https://tailwindcss.com/docs/rotate
       */
      rotate: [{
        rotate: ne()
      }],
      /**
       * Rotate X
       * @see https://tailwindcss.com/docs/rotate
       */
      "rotate-x": [{
        "rotate-x": ne()
      }],
      /**
       * Rotate Y
       * @see https://tailwindcss.com/docs/rotate
       */
      "rotate-y": [{
        "rotate-y": ne()
      }],
      /**
       * Rotate Z
       * @see https://tailwindcss.com/docs/rotate
       */
      "rotate-z": [{
        "rotate-z": ne()
      }],
      /**
       * Scale
       * @see https://tailwindcss.com/docs/scale
       */
      scale: [{
        scale: U()
      }],
      /**
       * Scale X
       * @see https://tailwindcss.com/docs/scale
       */
      "scale-x": [{
        "scale-x": U()
      }],
      /**
       * Scale Y
       * @see https://tailwindcss.com/docs/scale
       */
      "scale-y": [{
        "scale-y": U()
      }],
      /**
       * Scale Z
       * @see https://tailwindcss.com/docs/scale
       */
      "scale-z": [{
        "scale-z": U()
      }],
      /**
       * Scale 3D
       * @see https://tailwindcss.com/docs/scale
       */
      "scale-3d": ["scale-3d"],
      /**
       * Skew
       * @see https://tailwindcss.com/docs/skew
       */
      skew: [{
        skew: Y()
      }],
      /**
       * Skew X
       * @see https://tailwindcss.com/docs/skew
       */
      "skew-x": [{
        "skew-x": Y()
      }],
      /**
       * Skew Y
       * @see https://tailwindcss.com/docs/skew
       */
      "skew-y": [{
        "skew-y": Y()
      }],
      /**
       * Transform
       * @see https://tailwindcss.com/docs/transform
       */
      transform: [{
        transform: [T, R, "", "none", "gpu", "cpu"]
      }],
      /**
       * Transform Origin
       * @see https://tailwindcss.com/docs/transform-origin
       */
      "transform-origin": [{
        origin: k()
      }],
      /**
       * Transform Style
       * @see https://tailwindcss.com/docs/transform-style
       */
      "transform-style": [{
        transform: ["3d", "flat"]
      }],
      /**
       * Translate
       * @see https://tailwindcss.com/docs/translate
       */
      translate: [{
        translate: Q()
      }],
      /**
       * Translate X
       * @see https://tailwindcss.com/docs/translate
       */
      "translate-x": [{
        "translate-x": Q()
      }],
      /**
       * Translate Y
       * @see https://tailwindcss.com/docs/translate
       */
      "translate-y": [{
        "translate-y": Q()
      }],
      /**
       * Translate Z
       * @see https://tailwindcss.com/docs/translate
       */
      "translate-z": [{
        "translate-z": Q()
      }],
      /**
       * Translate None
       * @see https://tailwindcss.com/docs/translate
       */
      "translate-none": ["translate-none"],
      // ---------------------
      // --- Interactivity ---
      // ---------------------
      /**
       * Accent Color
       * @see https://tailwindcss.com/docs/accent-color
       */
      accent: [{
        accent: C()
      }],
      /**
       * Appearance
       * @see https://tailwindcss.com/docs/appearance
       */
      appearance: [{
        appearance: ["none", "auto"]
      }],
      /**
       * Caret Color
       * @see https://tailwindcss.com/docs/just-in-time-mode#caret-color-utilities
       */
      "caret-color": [{
        caret: C()
      }],
      /**
       * Color Scheme
       * @see https://tailwindcss.com/docs/color-scheme
       */
      "color-scheme": [{
        scheme: ["normal", "dark", "light", "light-dark", "only-dark", "only-light"]
      }],
      /**
       * Cursor
       * @see https://tailwindcss.com/docs/cursor
       */
      cursor: [{
        cursor: ["auto", "default", "pointer", "wait", "text", "move", "help", "not-allowed", "none", "context-menu", "progress", "cell", "crosshair", "vertical-text", "alias", "copy", "no-drop", "grab", "grabbing", "all-scroll", "col-resize", "row-resize", "n-resize", "e-resize", "s-resize", "w-resize", "ne-resize", "nw-resize", "se-resize", "sw-resize", "ew-resize", "ns-resize", "nesw-resize", "nwse-resize", "zoom-in", "zoom-out", T, R]
      }],
      /**
       * Field Sizing
       * @see https://tailwindcss.com/docs/field-sizing
       */
      "field-sizing": [{
        "field-sizing": ["fixed", "content"]
      }],
      /**
       * Pointer Events
       * @see https://tailwindcss.com/docs/pointer-events
       */
      "pointer-events": [{
        "pointer-events": ["auto", "none"]
      }],
      /**
       * Resize
       * @see https://tailwindcss.com/docs/resize
       */
      resize: [{
        resize: ["none", "", "y", "x"]
      }],
      /**
       * Scroll Behavior
       * @see https://tailwindcss.com/docs/scroll-behavior
       */
      "scroll-behavior": [{
        scroll: ["auto", "smooth"]
      }],
      /**
       * Scroll Margin
       * @see https://tailwindcss.com/docs/scroll-margin
       */
      "scroll-m": [{
        "scroll-m": S()
      }],
      /**
       * Scroll Margin X
       * @see https://tailwindcss.com/docs/scroll-margin
       */
      "scroll-mx": [{
        "scroll-mx": S()
      }],
      /**
       * Scroll Margin Y
       * @see https://tailwindcss.com/docs/scroll-margin
       */
      "scroll-my": [{
        "scroll-my": S()
      }],
      /**
       * Scroll Margin Start
       * @see https://tailwindcss.com/docs/scroll-margin
       */
      "scroll-ms": [{
        "scroll-ms": S()
      }],
      /**
       * Scroll Margin End
       * @see https://tailwindcss.com/docs/scroll-margin
       */
      "scroll-me": [{
        "scroll-me": S()
      }],
      /**
       * Scroll Margin Top
       * @see https://tailwindcss.com/docs/scroll-margin
       */
      "scroll-mt": [{
        "scroll-mt": S()
      }],
      /**
       * Scroll Margin Right
       * @see https://tailwindcss.com/docs/scroll-margin
       */
      "scroll-mr": [{
        "scroll-mr": S()
      }],
      /**
       * Scroll Margin Bottom
       * @see https://tailwindcss.com/docs/scroll-margin
       */
      "scroll-mb": [{
        "scroll-mb": S()
      }],
      /**
       * Scroll Margin Left
       * @see https://tailwindcss.com/docs/scroll-margin
       */
      "scroll-ml": [{
        "scroll-ml": S()
      }],
      /**
       * Scroll Padding
       * @see https://tailwindcss.com/docs/scroll-padding
       */
      "scroll-p": [{
        "scroll-p": S()
      }],
      /**
       * Scroll Padding X
       * @see https://tailwindcss.com/docs/scroll-padding
       */
      "scroll-px": [{
        "scroll-px": S()
      }],
      /**
       * Scroll Padding Y
       * @see https://tailwindcss.com/docs/scroll-padding
       */
      "scroll-py": [{
        "scroll-py": S()
      }],
      /**
       * Scroll Padding Start
       * @see https://tailwindcss.com/docs/scroll-padding
       */
      "scroll-ps": [{
        "scroll-ps": S()
      }],
      /**
       * Scroll Padding End
       * @see https://tailwindcss.com/docs/scroll-padding
       */
      "scroll-pe": [{
        "scroll-pe": S()
      }],
      /**
       * Scroll Padding Top
       * @see https://tailwindcss.com/docs/scroll-padding
       */
      "scroll-pt": [{
        "scroll-pt": S()
      }],
      /**
       * Scroll Padding Right
       * @see https://tailwindcss.com/docs/scroll-padding
       */
      "scroll-pr": [{
        "scroll-pr": S()
      }],
      /**
       * Scroll Padding Bottom
       * @see https://tailwindcss.com/docs/scroll-padding
       */
      "scroll-pb": [{
        "scroll-pb": S()
      }],
      /**
       * Scroll Padding Left
       * @see https://tailwindcss.com/docs/scroll-padding
       */
      "scroll-pl": [{
        "scroll-pl": S()
      }],
      /**
       * Scroll Snap Align
       * @see https://tailwindcss.com/docs/scroll-snap-align
       */
      "snap-align": [{
        snap: ["start", "end", "center", "align-none"]
      }],
      /**
       * Scroll Snap Stop
       * @see https://tailwindcss.com/docs/scroll-snap-stop
       */
      "snap-stop": [{
        snap: ["normal", "always"]
      }],
      /**
       * Scroll Snap Type
       * @see https://tailwindcss.com/docs/scroll-snap-type
       */
      "snap-type": [{
        snap: ["none", "x", "y", "both"]
      }],
      /**
       * Scroll Snap Type Strictness
       * @see https://tailwindcss.com/docs/scroll-snap-type
       */
      "snap-strictness": [{
        snap: ["mandatory", "proximity"]
      }],
      /**
       * Touch Action
       * @see https://tailwindcss.com/docs/touch-action
       */
      touch: [{
        touch: ["auto", "none", "manipulation"]
      }],
      /**
       * Touch Action X
       * @see https://tailwindcss.com/docs/touch-action
       */
      "touch-x": [{
        "touch-pan": ["x", "left", "right"]
      }],
      /**
       * Touch Action Y
       * @see https://tailwindcss.com/docs/touch-action
       */
      "touch-y": [{
        "touch-pan": ["y", "up", "down"]
      }],
      /**
       * Touch Action Pinch Zoom
       * @see https://tailwindcss.com/docs/touch-action
       */
      "touch-pz": ["touch-pinch-zoom"],
      /**
       * User Select
       * @see https://tailwindcss.com/docs/user-select
       */
      select: [{
        select: ["none", "text", "all", "auto"]
      }],
      /**
       * Will Change
       * @see https://tailwindcss.com/docs/will-change
       */
      "will-change": [{
        "will-change": ["auto", "scroll", "contents", "transform", T, R]
      }],
      // -----------
      // --- SVG ---
      // -----------
      /**
       * Fill
       * @see https://tailwindcss.com/docs/fill
       */
      fill: [{
        fill: ["none", ...C()]
      }],
      /**
       * Stroke Width
       * @see https://tailwindcss.com/docs/stroke-width
       */
      "stroke-w": [{
        stroke: [F, ot, ze, Jt]
      }],
      /**
       * Stroke
       * @see https://tailwindcss.com/docs/stroke
       */
      stroke: [{
        stroke: ["none", ...C()]
      }],
      // ---------------------
      // --- Accessibility ---
      // ---------------------
      /**
       * Forced Color Adjust
       * @see https://tailwindcss.com/docs/forced-color-adjust
       */
      "forced-color-adjust": [{
        "forced-color-adjust": ["auto", "none"]
      }]
    },
    conflictingClassGroups: {
      overflow: ["overflow-x", "overflow-y"],
      overscroll: ["overscroll-x", "overscroll-y"],
      inset: ["inset-x", "inset-y", "start", "end", "top", "right", "bottom", "left"],
      "inset-x": ["right", "left"],
      "inset-y": ["top", "bottom"],
      flex: ["basis", "grow", "shrink"],
      gap: ["gap-x", "gap-y"],
      p: ["px", "py", "ps", "pe", "pt", "pr", "pb", "pl"],
      px: ["pr", "pl"],
      py: ["pt", "pb"],
      m: ["mx", "my", "ms", "me", "mt", "mr", "mb", "ml"],
      mx: ["mr", "ml"],
      my: ["mt", "mb"],
      size: ["w", "h"],
      "font-size": ["leading"],
      "fvn-normal": ["fvn-ordinal", "fvn-slashed-zero", "fvn-figure", "fvn-spacing", "fvn-fraction"],
      "fvn-ordinal": ["fvn-normal"],
      "fvn-slashed-zero": ["fvn-normal"],
      "fvn-figure": ["fvn-normal"],
      "fvn-spacing": ["fvn-normal"],
      "fvn-fraction": ["fvn-normal"],
      "line-clamp": ["display", "overflow"],
      rounded: ["rounded-s", "rounded-e", "rounded-t", "rounded-r", "rounded-b", "rounded-l", "rounded-ss", "rounded-se", "rounded-ee", "rounded-es", "rounded-tl", "rounded-tr", "rounded-br", "rounded-bl"],
      "rounded-s": ["rounded-ss", "rounded-es"],
      "rounded-e": ["rounded-se", "rounded-ee"],
      "rounded-t": ["rounded-tl", "rounded-tr"],
      "rounded-r": ["rounded-tr", "rounded-br"],
      "rounded-b": ["rounded-br", "rounded-bl"],
      "rounded-l": ["rounded-tl", "rounded-bl"],
      "border-spacing": ["border-spacing-x", "border-spacing-y"],
      "border-w": ["border-w-x", "border-w-y", "border-w-s", "border-w-e", "border-w-t", "border-w-r", "border-w-b", "border-w-l"],
      "border-w-x": ["border-w-r", "border-w-l"],
      "border-w-y": ["border-w-t", "border-w-b"],
      "border-color": ["border-color-x", "border-color-y", "border-color-s", "border-color-e", "border-color-t", "border-color-r", "border-color-b", "border-color-l"],
      "border-color-x": ["border-color-r", "border-color-l"],
      "border-color-y": ["border-color-t", "border-color-b"],
      translate: ["translate-x", "translate-y", "translate-none"],
      "translate-none": ["translate", "translate-x", "translate-y", "translate-z"],
      "scroll-m": ["scroll-mx", "scroll-my", "scroll-ms", "scroll-me", "scroll-mt", "scroll-mr", "scroll-mb", "scroll-ml"],
      "scroll-mx": ["scroll-mr", "scroll-ml"],
      "scroll-my": ["scroll-mt", "scroll-mb"],
      "scroll-p": ["scroll-px", "scroll-py", "scroll-ps", "scroll-pe", "scroll-pt", "scroll-pr", "scroll-pb", "scroll-pl"],
      "scroll-px": ["scroll-pr", "scroll-pl"],
      "scroll-py": ["scroll-pt", "scroll-pb"],
      touch: ["touch-x", "touch-y", "touch-pz"],
      "touch-x": ["touch"],
      "touch-y": ["touch"],
      "touch-pz": ["touch"]
    },
    conflictingClassGroupModifiers: {
      "font-size": ["leading"]
    },
    orderSensitiveModifiers: ["*", "**", "after", "backdrop", "before", "details-content", "file", "first-letter", "first-line", "marker", "placeholder", "selection"]
  };
}, Li = /* @__PURE__ */ hi(Mi);
function oe(...e) {
  return Li(Ir(e));
}
const Di = ti(
  "inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-md text-sm font-medium transition-all disabled:pointer-events-none disabled:opacity-50 [&_svg]:pointer-events-none [&_svg:not([class*='size-'])]:size-4 shrink-0 [&_svg]:shrink-0 outline-none focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 aria-invalid:border-destructive",
  {
    variants: {
      variant: {
        default: "bg-primary text-primary-foreground hover:bg-primary/90",
        destructive: "bg-destructive text-white hover:bg-destructive/90 focus-visible:ring-destructive/20 dark:focus-visible:ring-destructive/40 dark:bg-destructive/60",
        outline: "border bg-background text-foreground hover:bg-accent hover:text-accent-foreground dark:bg-input/30 dark:border-input dark:hover:bg-input/50",
        secondary: "bg-secondary text-secondary-foreground hover:bg-secondary/80",
        ghost: "hover:bg-accent hover:text-accent-foreground dark:hover:bg-accent/50",
        link: "text-primary underline-offset-4 hover:underline"
      },
      size: {
        default: "h-9 px-4 py-2 has-[>svg]:px-3",
        sm: "h-8 rounded-md gap-1.5 px-3 has-[>svg]:px-2.5",
        lg: "h-10 rounded-md px-6 has-[>svg]:px-4",
        icon: "size-9 rounded-md"
      }
    },
    defaultVariants: {
      variant: "default",
      size: "default"
    }
  }
);
function bt({
  className: e,
  variant: t,
  size: n,
  asChild: r = !1,
  ...o
}) {
  return /* @__PURE__ */ u(
    r ? Ye : "button",
    {
      "data-slot": "button",
      className: oe(Di({ variant: t, size: n, className: e })),
      ...o
    }
  );
}
function Fi({ className: e, ...t }) {
  return /* @__PURE__ */ u(
    "div",
    {
      "data-slot": "card",
      className: oe(
        "bg-card text-card-foreground flex flex-col gap-6 rounded-xl border",
        e
      ),
      ...t
    }
  );
}
function zi({ className: e, ...t }) {
  return /* @__PURE__ */ u(
    "div",
    {
      "data-slot": "card-header",
      className: oe(
        "@container/card-header grid auto-rows-min grid-rows-[auto_auto] items-start gap-1.5 px-6 pt-6 has-data-[slot=card-action]:grid-cols-[1fr_auto] [.border-b]:pb-6",
        e
      ),
      ...t
    }
  );
}
function Bi({ className: e, ...t }) {
  return /* @__PURE__ */ u(
    "h4",
    {
      "data-slot": "card-title",
      className: oe("leading-none", e),
      ...t
    }
  );
}
function $i({ className: e, ...t }) {
  return /* @__PURE__ */ u(
    "p",
    {
      "data-slot": "card-description",
      className: oe("text-muted-foreground", e),
      ...t
    }
  );
}
function Wi({ className: e, ...t }) {
  return /* @__PURE__ */ u(
    "div",
    {
      "data-slot": "card-content",
      className: oe("px-6 [&:last-child]:pb-6", e),
      ...t
    }
  );
}
const Vi = globalThis.__GLOBALS__.ReactDOM, { createPortal: jr, findDOMNode: vu, flushSync: Gr, hydrate: bu, render: yu, unmountComponentAtNode: wu, unstable_batchedUpdates: xu, unstable_renderSubtreeIntoContainer: Su, version: Cu } = globalThis.__GLOBALS__.ReactDOM;
var Hi = [
  "a",
  "button",
  "div",
  "form",
  "h2",
  "h3",
  "img",
  "input",
  "label",
  "li",
  "nav",
  "ol",
  "p",
  "span",
  "svg",
  "ul"
], X = Hi.reduce((e, t) => {
  const n = M((r, o) => {
    const { asChild: a, ...i } = r, s = a ? Ye : t;
    return typeof window < "u" && (window[Symbol.for("radix-ui")] = !0), /* @__PURE__ */ u(s, { ...i, ref: o });
  });
  return n.displayName = `Primitive.${t}`, { ...e, [t]: n };
}, {});
function ji(e, t) {
  e && Gr(() => e.dispatchEvent(t));
}
var Gi = "Label", Ur = M((e, t) => /* @__PURE__ */ u(
  X.label,
  {
    ...e,
    ref: t,
    onMouseDown: (n) => {
      n.target.closest("button, input, select, textarea") || (e.onMouseDown?.(n), !n.defaultPrevented && n.detail > 1 && n.preventDefault());
    }
  }
));
Ur.displayName = Gi;
var Ui = Ur;
function Be({
  className: e,
  ...t
}) {
  return /* @__PURE__ */ u(
    Ui,
    {
      "data-slot": "label",
      className: oe(
        "flex items-center gap-2 text-sm leading-none font-medium select-none group-data-[disabled=true]:pointer-events-none group-data-[disabled=true]:opacity-50 peer-disabled:cursor-not-allowed peer-disabled:opacity-50",
        e
      ),
      ...t
    }
  );
}
function K(e, t, { checkForDefaultPrevented: n = !0 } = {}) {
  return function(o) {
    if (e?.(o), n === !1 || !o.defaultPrevented)
      return t?.(o);
  };
}
function Ve(e, t = []) {
  let n = [];
  function r(a, i) {
    const s = st(i), c = n.length;
    n = [...n, i];
    const l = (p) => {
      const { scope: h, children: m, ...g } = p, d = h?.[e]?.[c] || s, v = fe(() => g, Object.values(g));
      return /* @__PURE__ */ u(d.Provider, { value: v, children: m });
    };
    l.displayName = a + "Provider";
    function f(p, h) {
      const m = h?.[e]?.[c] || s, g = ft(m);
      if (g) return g;
      if (i !== void 0) return i;
      throw new Error(`\`${p}\` must be used within \`${a}\``);
    }
    return [l, f];
  }
  const o = () => {
    const a = n.map((i) => st(i));
    return function(s) {
      const c = s?.[e] || a;
      return fe(
        () => ({ [`__scope${e}`]: { ...s, [e]: c } }),
        [s, c]
      );
    };
  };
  return o.scopeName = e, [r, Ki(o, ...t)];
}
function Ki(...e) {
  const t = e[0];
  if (e.length === 1) return t;
  const n = () => {
    const r = e.map((o) => ({
      useScope: o(),
      scopeName: o.scopeName
    }));
    return function(a) {
      const i = r.reduce((s, { useScope: c, scopeName: l }) => {
        const p = c(a)[`__scope${l}`];
        return { ...s, ...p };
      }, {});
      return fe(() => ({ [`__scope${t.scopeName}`]: i }), [i]);
    };
  };
  return n.scopeName = t.scopeName, n;
}
function Kr(e) {
  const t = e + "CollectionProvider", [n, r] = Ve(t), [o, a] = n(
    t,
    { collectionRef: { current: null }, itemMap: /* @__PURE__ */ new Map() }
  ), i = (m) => {
    const { scope: g, children: d } = m, v = _e.useRef(null), b = _e.useRef(/* @__PURE__ */ new Map()).current;
    return /* @__PURE__ */ u(o, { scope: g, itemMap: b, collectionRef: v, children: d });
  };
  i.displayName = t;
  const s = e + "CollectionSlot", c = _e.forwardRef(
    (m, g) => {
      const { scope: d, children: v } = m, b = a(s, d), y = ee(g, b.collectionRef);
      return /* @__PURE__ */ u(Ye, { ref: y, children: v });
    }
  );
  c.displayName = s;
  const l = e + "CollectionItemSlot", f = "data-radix-collection-item", p = _e.forwardRef(
    (m, g) => {
      const { scope: d, children: v, ...b } = m, y = _e.useRef(null), w = ee(g, y), N = a(l, d);
      return _e.useEffect(() => (N.itemMap.set(y, { ref: y, ...b }), () => void N.itemMap.delete(y))), /* @__PURE__ */ u(Ye, { [f]: "", ref: w, children: v });
    }
  );
  p.displayName = l;
  function h(m) {
    const g = a(e + "CollectionConsumer", m);
    return _e.useCallback(() => {
      const v = g.collectionRef.current;
      if (!v) return [];
      const b = Array.from(v.querySelectorAll(`[${f}]`));
      return Array.from(g.itemMap.values()).sort(
        (N, k) => b.indexOf(N.ref.current) - b.indexOf(k.ref.current)
      );
    }, [g.collectionRef, g.itemMap]);
  }
  return [
    { Provider: i, Slot: c, ItemSlot: p },
    h,
    r
  ];
}
var ie = globalThis?.document ? Ft : () => {
}, qi = Xa.useId || (() => {
}), Yi = 0;
function zt(e) {
  const [t, n] = I(qi());
  return ie(() => {
    n((r) => r ?? String(Yi++));
  }, [e]), e || (t ? `radix-${t}` : "");
}
function Se(e) {
  const t = L(e);
  return H(() => {
    t.current = e;
  }), fe(() => (...n) => t.current?.(...n), []);
}
function lt({
  prop: e,
  defaultProp: t,
  onChange: n = () => {
  }
}) {
  const [r, o] = Xi({ defaultProp: t, onChange: n }), a = e !== void 0, i = a ? e : r, s = Se(n), c = G(
    (l) => {
      if (a) {
        const p = typeof l == "function" ? l(e) : l;
        p !== e && s(p);
      } else
        o(l);
    },
    [a, e, o, s]
  );
  return [i, c];
}
function Xi({
  defaultProp: e,
  onChange: t
}) {
  const n = I(e), [r] = n, o = L(r), a = Se(t);
  return H(() => {
    o.current !== r && (a(r), o.current = r);
  }, [r, o, a]), n;
}
var Zi = st(void 0);
function Pn(e) {
  const t = ft(Zi);
  return e || t || "ltr";
}
var en = "rovingFocusGroup.onEntryFocus", Qi = { bubbles: !1, cancelable: !0 }, Bt = "RovingFocusGroup", [hn, qr, Ji] = Kr(Bt), [es, Yr] = Ve(
  Bt,
  [Ji]
), [ts, ns] = es(Bt), Xr = M(
  (e, t) => /* @__PURE__ */ u(hn.Provider, { scope: e.__scopeRovingFocusGroup, children: /* @__PURE__ */ u(hn.Slot, { scope: e.__scopeRovingFocusGroup, children: /* @__PURE__ */ u(rs, { ...e, ref: t }) }) })
);
Xr.displayName = Bt;
var rs = M((e, t) => {
  const {
    __scopeRovingFocusGroup: n,
    orientation: r,
    loop: o = !1,
    dir: a,
    currentTabStopId: i,
    defaultCurrentTabStopId: s,
    onCurrentTabStopIdChange: c,
    onEntryFocus: l,
    preventScrollOnEntryFocus: f = !1,
    ...p
  } = e, h = L(null), m = ee(t, h), g = Pn(a), [d = null, v] = lt({
    prop: i,
    defaultProp: s,
    onChange: c
  }), [b, y] = I(!1), w = Se(l), N = qr(n), k = L(!1), [_, E] = I(0);
  return H(() => {
    const S = h.current;
    if (S)
      return S.addEventListener(en, w), () => S.removeEventListener(en, w);
  }, [w]), /* @__PURE__ */ u(
    ts,
    {
      scope: n,
      orientation: r,
      dir: g,
      loop: o,
      currentTabStopId: d,
      onItemFocus: G(
        (S) => v(S),
        [v]
      ),
      onItemShiftTab: G(() => y(!0), []),
      onFocusableItemAdd: G(
        () => E((S) => S + 1),
        []
      ),
      onFocusableItemRemove: G(
        () => E((S) => S - 1),
        []
      ),
      children: /* @__PURE__ */ u(
        X.div,
        {
          tabIndex: b || _ === 0 ? -1 : 0,
          "data-orientation": r,
          ...p,
          ref: m,
          style: { outline: "none", ...e.style },
          onMouseDown: K(e.onMouseDown, () => {
            k.current = !0;
          }),
          onFocus: K(e.onFocus, (S) => {
            const x = !k.current;
            if (S.target === S.currentTarget && x && !b) {
              const D = new CustomEvent(en, Qi);
              if (S.currentTarget.dispatchEvent(D), !D.defaultPrevented) {
                const W = N().filter((O) => O.focusable), z = W.find((O) => O.active), V = W.find((O) => O.id === d), j = [z, V, ...W].filter(
                  Boolean
                ).map((O) => O.ref.current);
                Jr(j, f);
              }
            }
            k.current = !1;
          }),
          onBlur: K(e.onBlur, () => y(!1))
        }
      )
    }
  );
}), Zr = "RovingFocusGroupItem", Qr = M(
  (e, t) => {
    const {
      __scopeRovingFocusGroup: n,
      focusable: r = !0,
      active: o = !1,
      tabStopId: a,
      ...i
    } = e, s = zt(), c = a || s, l = ns(Zr, n), f = l.currentTabStopId === c, p = qr(n), { onFocusableItemAdd: h, onFocusableItemRemove: m } = l;
    return H(() => {
      if (r)
        return h(), () => m();
    }, [r, h, m]), /* @__PURE__ */ u(
      hn.ItemSlot,
      {
        scope: n,
        id: c,
        focusable: r,
        active: o,
        children: /* @__PURE__ */ u(
          X.span,
          {
            tabIndex: f ? 0 : -1,
            "data-orientation": l.orientation,
            ...i,
            ref: t,
            onMouseDown: K(e.onMouseDown, (g) => {
              r ? l.onItemFocus(c) : g.preventDefault();
            }),
            onFocus: K(e.onFocus, () => l.onItemFocus(c)),
            onKeyDown: K(e.onKeyDown, (g) => {
              if (g.key === "Tab" && g.shiftKey) {
                l.onItemShiftTab();
                return;
              }
              if (g.target !== g.currentTarget) return;
              const d = is(g, l.orientation, l.dir);
              if (d !== void 0) {
                if (g.metaKey || g.ctrlKey || g.altKey || g.shiftKey) return;
                g.preventDefault();
                let b = p().filter((y) => y.focusable).map((y) => y.ref.current);
                if (d === "last") b.reverse();
                else if (d === "prev" || d === "next") {
                  d === "prev" && b.reverse();
                  const y = b.indexOf(g.currentTarget);
                  b = l.loop ? ss(b, y + 1) : b.slice(y + 1);
                }
                setTimeout(() => Jr(b));
              }
            })
          }
        )
      }
    );
  }
);
Qr.displayName = Zr;
var os = {
  ArrowLeft: "prev",
  ArrowUp: "prev",
  ArrowRight: "next",
  ArrowDown: "next",
  PageUp: "first",
  Home: "first",
  PageDown: "last",
  End: "last"
};
function as(e, t) {
  return t !== "rtl" ? e : e === "ArrowLeft" ? "ArrowRight" : e === "ArrowRight" ? "ArrowLeft" : e;
}
function is(e, t, n) {
  const r = as(e.key, n);
  if (!(t === "vertical" && ["ArrowLeft", "ArrowRight"].includes(r)) && !(t === "horizontal" && ["ArrowUp", "ArrowDown"].includes(r)))
    return os[r];
}
function Jr(e, t = !1) {
  const n = document.activeElement;
  for (const r of e)
    if (r === n || (r.focus({ preventScroll: t }), document.activeElement !== n)) return;
}
function ss(e, t) {
  return e.map((n, r) => e[(t + r) % e.length]);
}
var cs = Xr, ls = Qr;
function An(e) {
  const [t, n] = I(void 0);
  return ie(() => {
    if (e) {
      n({ width: e.offsetWidth, height: e.offsetHeight });
      const r = new ResizeObserver((o) => {
        if (!Array.isArray(o) || !o.length)
          return;
        const a = o[0];
        let i, s;
        if ("borderBoxSize" in a) {
          const c = a.borderBoxSize, l = Array.isArray(c) ? c[0] : c;
          i = l.inlineSize, s = l.blockSize;
        } else
          i = e.offsetWidth, s = e.offsetHeight;
        n({ width: i, height: s });
      });
      return r.observe(e, { box: "border-box" }), () => r.unobserve(e);
    } else
      n(void 0);
  }, [e]), t;
}
function Rn(e) {
  const t = L({ value: e, previous: e });
  return fe(() => (t.current.value !== e && (t.current.previous = t.current.value, t.current.value = e), t.current.previous), [e]);
}
function ds(e, t) {
  return Tr((n, r) => t[n][r] ?? n, e);
}
var eo = (e) => {
  const { present: t, children: n } = e, r = us(t), o = typeof n == "function" ? n({ present: r.isPresent }) : Pe.only(n), a = ee(r.ref, fs(o));
  return typeof n == "function" || r.isPresent ? Ze(o, { ref: a }) : null;
};
eo.displayName = "Presence";
function us(e) {
  const [t, n] = I(), r = L({}), o = L(e), a = L("none"), i = e ? "mounted" : "unmounted", [s, c] = ds(i, {
    mounted: {
      UNMOUNT: "unmounted",
      ANIMATION_OUT: "unmountSuspended"
    },
    unmountSuspended: {
      MOUNT: "mounted",
      ANIMATION_END: "unmounted"
    },
    unmounted: {
      MOUNT: "mounted"
    }
  });
  return H(() => {
    const l = yt(r.current);
    a.current = s === "mounted" ? l : "none";
  }, [s]), ie(() => {
    const l = r.current, f = o.current;
    if (f !== e) {
      const h = a.current, m = yt(l);
      e ? c("MOUNT") : m === "none" || l?.display === "none" ? c("UNMOUNT") : c(f && h !== m ? "ANIMATION_OUT" : "UNMOUNT"), o.current = e;
    }
  }, [e, c]), ie(() => {
    if (t) {
      let l;
      const f = t.ownerDocument.defaultView ?? window, p = (m) => {
        const d = yt(r.current).includes(m.animationName);
        if (m.target === t && d && (c("ANIMATION_END"), !o.current)) {
          const v = t.style.animationFillMode;
          t.style.animationFillMode = "forwards", l = f.setTimeout(() => {
            t.style.animationFillMode === "forwards" && (t.style.animationFillMode = v);
          });
        }
      }, h = (m) => {
        m.target === t && (a.current = yt(r.current));
      };
      return t.addEventListener("animationstart", h), t.addEventListener("animationcancel", p), t.addEventListener("animationend", p), () => {
        f.clearTimeout(l), t.removeEventListener("animationstart", h), t.removeEventListener("animationcancel", p), t.removeEventListener("animationend", p);
      };
    } else
      c("ANIMATION_END");
  }, [t, c]), {
    isPresent: ["mounted", "unmountSuspended"].includes(s),
    ref: G((l) => {
      l && (r.current = getComputedStyle(l)), n(l);
    }, [])
  };
}
function yt(e) {
  return e?.animationName || "none";
}
function fs(e) {
  let t = Object.getOwnPropertyDescriptor(e.props, "ref")?.get, n = t && "isReactWarning" in t && t.isReactWarning;
  return n ? e.ref : (t = Object.getOwnPropertyDescriptor(e, "ref")?.get, n = t && "isReactWarning" in t && t.isReactWarning, n ? e.props.ref : e.props.ref || e.ref);
}
var Tn = "Radio", [ps, to] = Ve(Tn), [ms, hs] = ps(Tn), no = M(
  (e, t) => {
    const {
      __scopeRadio: n,
      name: r,
      checked: o = !1,
      required: a,
      disabled: i,
      value: s = "on",
      onCheck: c,
      form: l,
      ...f
    } = e, [p, h] = I(null), m = ee(t, (v) => h(v)), g = L(!1), d = p ? l || !!p.closest("form") : !0;
    return /* @__PURE__ */ P(ms, { scope: n, checked: o, disabled: i, children: [
      /* @__PURE__ */ u(
        X.button,
        {
          type: "button",
          role: "radio",
          "aria-checked": o,
          "data-state": ao(o),
          "data-disabled": i ? "" : void 0,
          disabled: i,
          value: s,
          ...f,
          ref: m,
          onClick: K(e.onClick, (v) => {
            o || c?.(), d && (g.current = v.isPropagationStopped(), g.current || v.stopPropagation());
          })
        }
      ),
      d && /* @__PURE__ */ u(
        gs,
        {
          control: p,
          bubbles: !g.current,
          name: r,
          value: s,
          checked: o,
          required: a,
          disabled: i,
          form: l,
          style: { transform: "translateX(-100%)" }
        }
      )
    ] });
  }
);
no.displayName = Tn;
var ro = "RadioIndicator", oo = M(
  (e, t) => {
    const { __scopeRadio: n, forceMount: r, ...o } = e, a = hs(ro, n);
    return /* @__PURE__ */ u(eo, { present: r || a.checked, children: /* @__PURE__ */ u(
      X.span,
      {
        "data-state": ao(a.checked),
        "data-disabled": a.disabled ? "" : void 0,
        ...o,
        ref: t
      }
    ) });
  }
);
oo.displayName = ro;
var gs = (e) => {
  const { control: t, checked: n, bubbles: r = !0, ...o } = e, a = L(null), i = Rn(n), s = An(t);
  return H(() => {
    const c = a.current, l = window.HTMLInputElement.prototype, p = Object.getOwnPropertyDescriptor(l, "checked").set;
    if (i !== n && p) {
      const h = new Event("click", { bubbles: r });
      p.call(c, n), c.dispatchEvent(h);
    }
  }, [i, n, r]), /* @__PURE__ */ u(
    "input",
    {
      type: "radio",
      "aria-hidden": !0,
      defaultChecked: n,
      ...o,
      tabIndex: -1,
      ref: a,
      style: {
        ...e.style,
        ...s,
        position: "absolute",
        pointerEvents: "none",
        opacity: 0,
        margin: 0
      }
    }
  );
};
function ao(e) {
  return e ? "checked" : "unchecked";
}
var vs = ["ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight"], _n = "RadioGroup", [bs] = Ve(_n, [
  Yr,
  to
]), io = Yr(), so = to(), [ys, ws] = bs(_n), co = M(
  (e, t) => {
    const {
      __scopeRadioGroup: n,
      name: r,
      defaultValue: o,
      value: a,
      required: i = !1,
      disabled: s = !1,
      orientation: c,
      dir: l,
      loop: f = !0,
      onValueChange: p,
      ...h
    } = e, m = io(n), g = Pn(l), [d, v] = lt({
      prop: a,
      defaultProp: o,
      onChange: p
    });
    return /* @__PURE__ */ u(
      ys,
      {
        scope: n,
        name: r,
        required: i,
        disabled: s,
        value: d,
        onValueChange: v,
        children: /* @__PURE__ */ u(
          cs,
          {
            asChild: !0,
            ...m,
            orientation: c,
            dir: g,
            loop: f,
            children: /* @__PURE__ */ u(
              X.div,
              {
                role: "radiogroup",
                "aria-required": i,
                "aria-orientation": c,
                "data-disabled": s ? "" : void 0,
                dir: g,
                ...h,
                ref: t
              }
            )
          }
        )
      }
    );
  }
);
co.displayName = _n;
var lo = "RadioGroupItem", uo = M(
  (e, t) => {
    const { __scopeRadioGroup: n, disabled: r, ...o } = e, a = ws(lo, n), i = a.disabled || r, s = io(n), c = so(n), l = L(null), f = ee(t, l), p = a.value === o.value, h = L(!1);
    return H(() => {
      const m = (d) => {
        vs.includes(d.key) && (h.current = !0);
      }, g = () => h.current = !1;
      return document.addEventListener("keydown", m), document.addEventListener("keyup", g), () => {
        document.removeEventListener("keydown", m), document.removeEventListener("keyup", g);
      };
    }, []), /* @__PURE__ */ u(
      ls,
      {
        asChild: !0,
        ...s,
        focusable: !i,
        active: p,
        children: /* @__PURE__ */ u(
          no,
          {
            disabled: i,
            required: a.required,
            checked: p,
            ...c,
            ...o,
            name: a.name,
            ref: f,
            onCheck: () => a.onValueChange(o.value),
            onKeyDown: K((m) => {
              m.key === "Enter" && m.preventDefault();
            }),
            onFocus: K(o.onFocus, () => {
              h.current && l.current?.click();
            })
          }
        )
      }
    );
  }
);
uo.displayName = lo;
var xs = "RadioGroupIndicator", fo = M(
  (e, t) => {
    const { __scopeRadioGroup: n, ...r } = e, o = so(n);
    return /* @__PURE__ */ u(oo, { ...o, ...r, ref: t });
  }
);
fo.displayName = xs;
var Ss = co, Cs = uo, Ns = fo;
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const ks = (e) => e.replace(/([a-z0-9])([A-Z])/g, "$1-$2").toLowerCase(), Es = (e) => e.replace(
  /^([A-Z])|[\s-_]+(\w)/g,
  (t, n, r) => r ? r.toUpperCase() : n.toLowerCase()
), Xn = (e) => {
  const t = Es(e);
  return t.charAt(0).toUpperCase() + t.slice(1);
}, po = (...e) => e.filter((t, n, r) => !!t && t.trim() !== "" && r.indexOf(t) === n).join(" ").trim();
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
var Ps = {
  xmlns: "http://www.w3.org/2000/svg",
  width: 24,
  height: 24,
  viewBox: "0 0 24 24",
  fill: "none",
  stroke: "currentColor",
  strokeWidth: 2,
  strokeLinecap: "round",
  strokeLinejoin: "round"
};
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const As = M(
  ({
    color: e = "currentColor",
    size: t = 24,
    strokeWidth: n = 2,
    absoluteStrokeWidth: r,
    className: o = "",
    children: a,
    iconNode: i,
    ...s
  }, c) => ce(
    "svg",
    {
      ref: c,
      ...Ps,
      width: t,
      height: t,
      stroke: e,
      strokeWidth: r ? Number(n) * 24 / Number(t) : n,
      className: po("lucide", o),
      ...s
    },
    [
      ...i.map(([l, f]) => ce(l, f)),
      ...Array.isArray(a) ? a : [a]
    ]
  )
);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const de = (e, t) => {
  const n = M(
    ({ className: r, ...o }, a) => ce(As, {
      ref: a,
      iconNode: t,
      className: po(
        `lucide-${ks(Xn(e))}`,
        `lucide-${e}`,
        r
      ),
      ...o
    })
  );
  return n.displayName = Xn(e), n;
};
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const Rs = [["path", { d: "M20 6 9 17l-5-5", key: "1gmf2c" }]], Ts = de("check", Rs);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const _s = [["path", { d: "m6 9 6 6 6-6", key: "qrunsl" }]], mo = de("chevron-down", _s);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const Os = [["path", { d: "m15 18-6-6 6-6", key: "1wnfg3" }]], Is = de("chevron-left", Os);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const Ms = [["path", { d: "m9 18 6-6-6-6", key: "mthhwq" }]], Ls = de("chevron-right", Ms);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const Ds = [["path", { d: "m18 15-6-6-6 6", key: "153udz" }]], Fs = de("chevron-up", Ds);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const zs = [
  ["circle", { cx: "12", cy: "12", r: "10", key: "1mglay" }],
  ["path", { d: "m9 12 2 2 4-4", key: "dzmm74" }]
], wt = de("circle-check", zs);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const Bs = [["circle", { cx: "12", cy: "12", r: "10", key: "1mglay" }]], $s = de("circle", Bs);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const Ws = [
  ["path", { d: "M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4", key: "ih7n3h" }],
  ["polyline", { points: "7 10 12 15 17 10", key: "2ggqvy" }],
  ["line", { x1: "12", x2: "12", y1: "15", y2: "3", key: "1vk2je" }]
], Vs = de("download", Ws);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const Hs = [
  [
    "path",
    {
      d: "M20 10a1 1 0 0 0 1-1V6a1 1 0 0 0-1-1h-2.5a1 1 0 0 1-.8-.4l-.9-1.2A1 1 0 0 0 15 3h-2a1 1 0 0 0-1 1v5a1 1 0 0 0 1 1Z",
      key: "hod4my"
    }
  ],
  [
    "path",
    {
      d: "M20 21a1 1 0 0 0 1-1v-3a1 1 0 0 0-1-1h-2.9a1 1 0 0 1-.88-.55l-.42-.85a1 1 0 0 0-.92-.6H13a1 1 0 0 0-1 1v5a1 1 0 0 0 1 1Z",
      key: "w4yl2u"
    }
  ],
  ["path", { d: "M3 5a2 2 0 0 0 2 2h3", key: "f2jnh7" }],
  ["path", { d: "M3 3v13a2 2 0 0 0 2 2h3", key: "k8epm1" }]
], Zn = de("folder-tree", Hs);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const js = [
  ["line", { x1: "22", x2: "2", y1: "12", y2: "12", key: "1y58io" }],
  [
    "path",
    {
      d: "M5.45 5.11 2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.45-6.89A2 2 0 0 0 16.76 4H7.24a2 2 0 0 0-1.79 1.11z",
      key: "oot6mr"
    }
  ],
  ["line", { x1: "6", x2: "6.01", y1: "16", y2: "16", key: "sgf278" }],
  ["line", { x1: "10", x2: "10.01", y1: "16", y2: "16", key: "1l4acy" }]
], Qn = de("hard-drive", js);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const Gs = [
  ["rect", { width: "20", height: "14", x: "2", y: "3", rx: "2", key: "48i651" }],
  ["line", { x1: "8", x2: "16", y1: "21", y2: "21", key: "1svkeh" }],
  ["line", { x1: "12", x2: "12", y1: "17", y2: "21", key: "vw1qmm" }]
], Jn = de("monitor", Gs);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const Us = [
  [
    "path",
    {
      d: "M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z",
      key: "oel41y"
    }
  ]
], er = de("shield", Us);
/**
 * @license lucide-react v0.487.0 - ISC
 *
 * This source code is licensed under the ISC license.
 * See the LICENSE file in the root directory of this source tree.
 */
const Ks = [
  [
    "path",
    {
      d: "M4 14a1 1 0 0 1-.78-1.63l9.9-10.2a.5.5 0 0 1 .86.46l-1.92 6.02A1 1 0 0 0 13 10h7a1 1 0 0 1 .78 1.63l-9.9 10.2a.5.5 0 0 1-.86-.46l1.92-6.02A1 1 0 0 0 11 14z",
      key: "1xq2db"
    }
  ]
], tr = de("zap", Ks);
function nr({
  className: e,
  ...t
}) {
  return /* @__PURE__ */ u(
    Ss,
    {
      "data-slot": "radio-group",
      className: oe("grid gap-3", e),
      ...t
    }
  );
}
function rr({
  className: e,
  ...t
}) {
  return /* @__PURE__ */ u(
    Cs,
    {
      "data-slot": "radio-group-item",
      className: oe(
        "border-input text-primary focus-visible:border-ring focus-visible:ring-ring/50 aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 aria-invalid:border-destructive dark:bg-input/30 aspect-square size-4 shrink-0 rounded-full border shadow-xs transition-[color,box-shadow] outline-none focus-visible:ring-[3px] disabled:cursor-not-allowed disabled:opacity-50",
        e
      ),
      ...t,
      children: /* @__PURE__ */ u(
        Ns,
        {
          "data-slot": "radio-group-indicator",
          className: "relative flex items-center justify-center",
          children: /* @__PURE__ */ u($s, { className: "fill-primary absolute top-1/2 left-1/2 size-2 -translate-x-1/2 -translate-y-1/2" })
        }
      )
    }
  );
}
function xt({ className: e, type: t, ...n }) {
  return /* @__PURE__ */ u(
    "input",
    {
      type: t,
      "data-slot": "input",
      className: oe(
        "file:text-foreground placeholder:text-muted-foreground selection:bg-primary selection:text-primary-foreground dark:bg-input/30 border-input flex h-9 w-full min-w-0 rounded-md border px-3 py-1 text-base bg-input-background transition-[color,box-shadow] outline-none file:inline-flex file:h-7 file:border-0 file:bg-transparent file:text-sm file:font-medium disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50 md:text-sm",
        "focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px]",
        "aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 aria-invalid:border-destructive",
        e
      ),
      ...n
    }
  );
}
function or(e, [t, n]) {
  return Math.min(n, Math.max(t, e));
}
function qs(e, t = globalThis?.document) {
  const n = Se(e);
  H(() => {
    const r = (o) => {
      o.key === "Escape" && n(o);
    };
    return t.addEventListener("keydown", r, { capture: !0 }), () => t.removeEventListener("keydown", r, { capture: !0 });
  }, [n, t]);
}
var Ys = "DismissableLayer", gn = "dismissableLayer.update", Xs = "dismissableLayer.pointerDownOutside", Zs = "dismissableLayer.focusOutside", ar, ho = st({
  layers: /* @__PURE__ */ new Set(),
  layersWithOutsidePointerEventsDisabled: /* @__PURE__ */ new Set(),
  branches: /* @__PURE__ */ new Set()
}), go = M(
  (e, t) => {
    const {
      disableOutsidePointerEvents: n = !1,
      onEscapeKeyDown: r,
      onPointerDownOutside: o,
      onFocusOutside: a,
      onInteractOutside: i,
      onDismiss: s,
      ...c
    } = e, l = ft(ho), [f, p] = I(null), h = f?.ownerDocument ?? globalThis?.document, [, m] = I({}), g = ee(t, (E) => p(E)), d = Array.from(l.layers), [v] = [...l.layersWithOutsidePointerEventsDisabled].slice(-1), b = d.indexOf(v), y = f ? d.indexOf(f) : -1, w = l.layersWithOutsidePointerEventsDisabled.size > 0, N = y >= b, k = ec((E) => {
      const S = E.target, x = [...l.branches].some((D) => D.contains(S));
      !N || x || (o?.(E), i?.(E), E.defaultPrevented || s?.());
    }, h), _ = tc((E) => {
      const S = E.target;
      [...l.branches].some((D) => D.contains(S)) || (a?.(E), i?.(E), E.defaultPrevented || s?.());
    }, h);
    return qs((E) => {
      y === l.layers.size - 1 && (r?.(E), !E.defaultPrevented && s && (E.preventDefault(), s()));
    }, h), H(() => {
      if (f)
        return n && (l.layersWithOutsidePointerEventsDisabled.size === 0 && (ar = h.body.style.pointerEvents, h.body.style.pointerEvents = "none"), l.layersWithOutsidePointerEventsDisabled.add(f)), l.layers.add(f), ir(), () => {
          n && l.layersWithOutsidePointerEventsDisabled.size === 1 && (h.body.style.pointerEvents = ar);
        };
    }, [f, h, n, l]), H(() => () => {
      f && (l.layers.delete(f), l.layersWithOutsidePointerEventsDisabled.delete(f), ir());
    }, [f, l]), H(() => {
      const E = () => m({});
      return document.addEventListener(gn, E), () => document.removeEventListener(gn, E);
    }, []), /* @__PURE__ */ u(
      X.div,
      {
        ...c,
        ref: g,
        style: {
          pointerEvents: w ? N ? "auto" : "none" : void 0,
          ...e.style
        },
        onFocusCapture: K(e.onFocusCapture, _.onFocusCapture),
        onBlurCapture: K(e.onBlurCapture, _.onBlurCapture),
        onPointerDownCapture: K(
          e.onPointerDownCapture,
          k.onPointerDownCapture
        )
      }
    );
  }
);
go.displayName = Ys;
var Qs = "DismissableLayerBranch", Js = M((e, t) => {
  const n = ft(ho), r = L(null), o = ee(t, r);
  return H(() => {
    const a = r.current;
    if (a)
      return n.branches.add(a), () => {
        n.branches.delete(a);
      };
  }, [n.branches]), /* @__PURE__ */ u(X.div, { ...e, ref: o });
});
Js.displayName = Qs;
function ec(e, t = globalThis?.document) {
  const n = Se(e), r = L(!1), o = L(() => {
  });
  return H(() => {
    const a = (s) => {
      if (s.target && !r.current) {
        let c = function() {
          vo(
            Xs,
            n,
            l,
            { discrete: !0 }
          );
        };
        const l = { originalEvent: s };
        s.pointerType === "touch" ? (t.removeEventListener("click", o.current), o.current = c, t.addEventListener("click", o.current, { once: !0 })) : c();
      } else
        t.removeEventListener("click", o.current);
      r.current = !1;
    }, i = window.setTimeout(() => {
      t.addEventListener("pointerdown", a);
    }, 0);
    return () => {
      window.clearTimeout(i), t.removeEventListener("pointerdown", a), t.removeEventListener("click", o.current);
    };
  }, [t, n]), {
    // ensures we check React component tree (not just DOM tree)
    onPointerDownCapture: () => r.current = !0
  };
}
function tc(e, t = globalThis?.document) {
  const n = Se(e), r = L(!1);
  return H(() => {
    const o = (a) => {
      a.target && !r.current && vo(Zs, n, { originalEvent: a }, {
        discrete: !1
      });
    };
    return t.addEventListener("focusin", o), () => t.removeEventListener("focusin", o);
  }, [t, n]), {
    onFocusCapture: () => r.current = !0,
    onBlurCapture: () => r.current = !1
  };
}
function ir() {
  const e = new CustomEvent(gn);
  document.dispatchEvent(e);
}
function vo(e, t, n, { discrete: r }) {
  const o = n.originalEvent.target, a = new CustomEvent(e, { bubbles: !1, cancelable: !0, detail: n });
  t && o.addEventListener(e, t, { once: !0 }), r ? ji(o, a) : o.dispatchEvent(a);
}
var tn = 0;
function nc() {
  H(() => {
    const e = document.querySelectorAll("[data-radix-focus-guard]");
    return document.body.insertAdjacentElement("afterbegin", e[0] ?? sr()), document.body.insertAdjacentElement("beforeend", e[1] ?? sr()), tn++, () => {
      tn === 1 && document.querySelectorAll("[data-radix-focus-guard]").forEach((t) => t.remove()), tn--;
    };
  }, []);
}
function sr() {
  const e = document.createElement("span");
  return e.setAttribute("data-radix-focus-guard", ""), e.tabIndex = 0, e.style.outline = "none", e.style.opacity = "0", e.style.position = "fixed", e.style.pointerEvents = "none", e;
}
var nn = "focusScope.autoFocusOnMount", rn = "focusScope.autoFocusOnUnmount", cr = { bubbles: !1, cancelable: !0 }, rc = "FocusScope", bo = M((e, t) => {
  const {
    loop: n = !1,
    trapped: r = !1,
    onMountAutoFocus: o,
    onUnmountAutoFocus: a,
    ...i
  } = e, [s, c] = I(null), l = Se(o), f = Se(a), p = L(null), h = ee(t, (d) => c(d)), m = L({
    paused: !1,
    pause() {
      this.paused = !0;
    },
    resume() {
      this.paused = !1;
    }
  }).current;
  H(() => {
    if (r) {
      let d = function(w) {
        if (m.paused || !s) return;
        const N = w.target;
        s.contains(N) ? p.current = N : Oe(p.current, { select: !0 });
      }, v = function(w) {
        if (m.paused || !s) return;
        const N = w.relatedTarget;
        N !== null && (s.contains(N) || Oe(p.current, { select: !0 }));
      }, b = function(w) {
        if (document.activeElement === document.body)
          for (const k of w)
            k.removedNodes.length > 0 && Oe(s);
      };
      document.addEventListener("focusin", d), document.addEventListener("focusout", v);
      const y = new MutationObserver(b);
      return s && y.observe(s, { childList: !0, subtree: !0 }), () => {
        document.removeEventListener("focusin", d), document.removeEventListener("focusout", v), y.disconnect();
      };
    }
  }, [r, s, m.paused]), H(() => {
    if (s) {
      dr.add(m);
      const d = document.activeElement;
      if (!s.contains(d)) {
        const b = new CustomEvent(nn, cr);
        s.addEventListener(nn, l), s.dispatchEvent(b), b.defaultPrevented || (oc(lc(yo(s)), { select: !0 }), document.activeElement === d && Oe(s));
      }
      return () => {
        s.removeEventListener(nn, l), setTimeout(() => {
          const b = new CustomEvent(rn, cr);
          s.addEventListener(rn, f), s.dispatchEvent(b), b.defaultPrevented || Oe(d ?? document.body, { select: !0 }), s.removeEventListener(rn, f), dr.remove(m);
        }, 0);
      };
    }
  }, [s, l, f, m]);
  const g = G(
    (d) => {
      if (!n && !r || m.paused) return;
      const v = d.key === "Tab" && !d.altKey && !d.ctrlKey && !d.metaKey, b = document.activeElement;
      if (v && b) {
        const y = d.currentTarget, [w, N] = ac(y);
        w && N ? !d.shiftKey && b === N ? (d.preventDefault(), n && Oe(w, { select: !0 })) : d.shiftKey && b === w && (d.preventDefault(), n && Oe(N, { select: !0 })) : b === y && d.preventDefault();
      }
    },
    [n, r, m.paused]
  );
  return /* @__PURE__ */ u(X.div, { tabIndex: -1, ...i, ref: h, onKeyDown: g });
});
bo.displayName = rc;
function oc(e, { select: t = !1 } = {}) {
  const n = document.activeElement;
  for (const r of e)
    if (Oe(r, { select: t }), document.activeElement !== n) return;
}
function ac(e) {
  const t = yo(e), n = lr(t, e), r = lr(t.reverse(), e);
  return [n, r];
}
function yo(e) {
  const t = [], n = document.createTreeWalker(e, NodeFilter.SHOW_ELEMENT, {
    acceptNode: (r) => {
      const o = r.tagName === "INPUT" && r.type === "hidden";
      return r.disabled || r.hidden || o ? NodeFilter.FILTER_SKIP : r.tabIndex >= 0 ? NodeFilter.FILTER_ACCEPT : NodeFilter.FILTER_SKIP;
    }
  });
  for (; n.nextNode(); ) t.push(n.currentNode);
  return t;
}
function lr(e, t) {
  for (const n of e)
    if (!ic(n, { upTo: t })) return n;
}
function ic(e, { upTo: t }) {
  if (getComputedStyle(e).visibility === "hidden") return !0;
  for (; e; ) {
    if (t !== void 0 && e === t) return !1;
    if (getComputedStyle(e).display === "none") return !0;
    e = e.parentElement;
  }
  return !1;
}
function sc(e) {
  return e instanceof HTMLInputElement && "select" in e;
}
function Oe(e, { select: t = !1 } = {}) {
  if (e && e.focus) {
    const n = document.activeElement;
    e.focus({ preventScroll: !0 }), e !== n && sc(e) && t && e.select();
  }
}
var dr = cc();
function cc() {
  let e = [];
  return {
    add(t) {
      const n = e[0];
      t !== n && n?.pause(), e = ur(e, t), e.unshift(t);
    },
    remove(t) {
      e = ur(e, t), e[0]?.resume();
    }
  };
}
function ur(e, t) {
  const n = [...e], r = n.indexOf(t);
  return r !== -1 && n.splice(r, 1), n;
}
function lc(e) {
  return e.filter((t) => t.tagName !== "A");
}
const dc = ["top", "right", "bottom", "left"], Ie = Math.min, se = Math.max, Tt = Math.round, St = Math.floor, xe = (e) => ({
  x: e,
  y: e
}), uc = {
  left: "right",
  right: "left",
  bottom: "top",
  top: "bottom"
}, fc = {
  start: "end",
  end: "start"
};
function vn(e, t, n) {
  return se(e, Ie(t, n));
}
function Ae(e, t) {
  return typeof e == "function" ? e(t) : e;
}
function Re(e) {
  return e.split("-")[0];
}
function et(e) {
  return e.split("-")[1];
}
function On(e) {
  return e === "x" ? "y" : "x";
}
function In(e) {
  return e === "y" ? "height" : "width";
}
const pc = /* @__PURE__ */ new Set(["top", "bottom"]);
function we(e) {
  return pc.has(Re(e)) ? "y" : "x";
}
function Mn(e) {
  return On(we(e));
}
function mc(e, t, n) {
  n === void 0 && (n = !1);
  const r = et(e), o = Mn(e), a = In(o);
  let i = o === "x" ? r === (n ? "end" : "start") ? "right" : "left" : r === "start" ? "bottom" : "top";
  return t.reference[a] > t.floating[a] && (i = _t(i)), [i, _t(i)];
}
function hc(e) {
  const t = _t(e);
  return [bn(e), t, bn(t)];
}
function bn(e) {
  return e.replace(/start|end/g, (t) => fc[t]);
}
const fr = ["left", "right"], pr = ["right", "left"], gc = ["top", "bottom"], vc = ["bottom", "top"];
function bc(e, t, n) {
  switch (e) {
    case "top":
    case "bottom":
      return n ? t ? pr : fr : t ? fr : pr;
    case "left":
    case "right":
      return t ? gc : vc;
    default:
      return [];
  }
}
function yc(e, t, n, r) {
  const o = et(e);
  let a = bc(Re(e), n === "start", r);
  return o && (a = a.map((i) => i + "-" + o), t && (a = a.concat(a.map(bn)))), a;
}
function _t(e) {
  return e.replace(/left|right|bottom|top/g, (t) => uc[t]);
}
function wc(e) {
  return {
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    ...e
  };
}
function wo(e) {
  return typeof e != "number" ? wc(e) : {
    top: e,
    right: e,
    bottom: e,
    left: e
  };
}
function Ot(e) {
  const {
    x: t,
    y: n,
    width: r,
    height: o
  } = e;
  return {
    width: r,
    height: o,
    top: n,
    left: t,
    right: t + r,
    bottom: n + o,
    x: t,
    y: n
  };
}
function mr(e, t, n) {
  let {
    reference: r,
    floating: o
  } = e;
  const a = we(t), i = Mn(t), s = In(i), c = Re(t), l = a === "y", f = r.x + r.width / 2 - o.width / 2, p = r.y + r.height / 2 - o.height / 2, h = r[s] / 2 - o[s] / 2;
  let m;
  switch (c) {
    case "top":
      m = {
        x: f,
        y: r.y - o.height
      };
      break;
    case "bottom":
      m = {
        x: f,
        y: r.y + r.height
      };
      break;
    case "right":
      m = {
        x: r.x + r.width,
        y: p
      };
      break;
    case "left":
      m = {
        x: r.x - o.width,
        y: p
      };
      break;
    default:
      m = {
        x: r.x,
        y: r.y
      };
  }
  switch (et(t)) {
    case "start":
      m[i] -= h * (n && l ? -1 : 1);
      break;
    case "end":
      m[i] += h * (n && l ? -1 : 1);
      break;
  }
  return m;
}
const xc = async (e, t, n) => {
  const {
    placement: r = "bottom",
    strategy: o = "absolute",
    middleware: a = [],
    platform: i
  } = n, s = a.filter(Boolean), c = await (i.isRTL == null ? void 0 : i.isRTL(t));
  let l = await i.getElementRects({
    reference: e,
    floating: t,
    strategy: o
  }), {
    x: f,
    y: p
  } = mr(l, r, c), h = r, m = {}, g = 0;
  for (let d = 0; d < s.length; d++) {
    const {
      name: v,
      fn: b
    } = s[d], {
      x: y,
      y: w,
      data: N,
      reset: k
    } = await b({
      x: f,
      y: p,
      initialPlacement: r,
      placement: h,
      strategy: o,
      middlewareData: m,
      rects: l,
      platform: i,
      elements: {
        reference: e,
        floating: t
      }
    });
    f = y ?? f, p = w ?? p, m = {
      ...m,
      [v]: {
        ...m[v],
        ...N
      }
    }, k && g <= 50 && (g++, typeof k == "object" && (k.placement && (h = k.placement), k.rects && (l = k.rects === !0 ? await i.getElementRects({
      reference: e,
      floating: t,
      strategy: o
    }) : k.rects), {
      x: f,
      y: p
    } = mr(l, h, c)), d = -1);
  }
  return {
    x: f,
    y: p,
    placement: h,
    strategy: o,
    middlewareData: m
  };
};
async function dt(e, t) {
  var n;
  t === void 0 && (t = {});
  const {
    x: r,
    y: o,
    platform: a,
    rects: i,
    elements: s,
    strategy: c
  } = e, {
    boundary: l = "clippingAncestors",
    rootBoundary: f = "viewport",
    elementContext: p = "floating",
    altBoundary: h = !1,
    padding: m = 0
  } = Ae(t, e), g = wo(m), v = s[h ? p === "floating" ? "reference" : "floating" : p], b = Ot(await a.getClippingRect({
    element: (n = await (a.isElement == null ? void 0 : a.isElement(v))) == null || n ? v : v.contextElement || await (a.getDocumentElement == null ? void 0 : a.getDocumentElement(s.floating)),
    boundary: l,
    rootBoundary: f,
    strategy: c
  })), y = p === "floating" ? {
    x: r,
    y: o,
    width: i.floating.width,
    height: i.floating.height
  } : i.reference, w = await (a.getOffsetParent == null ? void 0 : a.getOffsetParent(s.floating)), N = await (a.isElement == null ? void 0 : a.isElement(w)) ? await (a.getScale == null ? void 0 : a.getScale(w)) || {
    x: 1,
    y: 1
  } : {
    x: 1,
    y: 1
  }, k = Ot(a.convertOffsetParentRelativeRectToViewportRelativeRect ? await a.convertOffsetParentRelativeRectToViewportRelativeRect({
    elements: s,
    rect: y,
    offsetParent: w,
    strategy: c
  }) : y);
  return {
    top: (b.top - k.top + g.top) / N.y,
    bottom: (k.bottom - b.bottom + g.bottom) / N.y,
    left: (b.left - k.left + g.left) / N.x,
    right: (k.right - b.right + g.right) / N.x
  };
}
const Sc = (e) => ({
  name: "arrow",
  options: e,
  async fn(t) {
    const {
      x: n,
      y: r,
      placement: o,
      rects: a,
      platform: i,
      elements: s,
      middlewareData: c
    } = t, {
      element: l,
      padding: f = 0
    } = Ae(e, t) || {};
    if (l == null)
      return {};
    const p = wo(f), h = {
      x: n,
      y: r
    }, m = Mn(o), g = In(m), d = await i.getDimensions(l), v = m === "y", b = v ? "top" : "left", y = v ? "bottom" : "right", w = v ? "clientHeight" : "clientWidth", N = a.reference[g] + a.reference[m] - h[m] - a.floating[g], k = h[m] - a.reference[m], _ = await (i.getOffsetParent == null ? void 0 : i.getOffsetParent(l));
    let E = _ ? _[w] : 0;
    (!E || !await (i.isElement == null ? void 0 : i.isElement(_))) && (E = s.floating[w] || a.floating[g]);
    const S = N / 2 - k / 2, x = E / 2 - d[g] / 2 - 1, D = Ie(p[b], x), W = Ie(p[y], x), z = D, V = E - d[g] - W, $ = E / 2 - d[g] / 2 + S, j = vn(z, $, V), O = !c.arrow && et(o) != null && $ !== j && a.reference[g] / 2 - ($ < z ? D : W) - d[g] / 2 < 0, B = O ? $ < z ? $ - z : $ - V : 0;
    return {
      [m]: h[m] + B,
      data: {
        [m]: j,
        centerOffset: $ - j - B,
        ...O && {
          alignmentOffset: B
        }
      },
      reset: O
    };
  }
}), Cc = function(e) {
  return e === void 0 && (e = {}), {
    name: "flip",
    options: e,
    async fn(t) {
      var n, r;
      const {
        placement: o,
        middlewareData: a,
        rects: i,
        initialPlacement: s,
        platform: c,
        elements: l
      } = t, {
        mainAxis: f = !0,
        crossAxis: p = !0,
        fallbackPlacements: h,
        fallbackStrategy: m = "bestFit",
        fallbackAxisSideDirection: g = "none",
        flipAlignment: d = !0,
        ...v
      } = Ae(e, t);
      if ((n = a.arrow) != null && n.alignmentOffset)
        return {};
      const b = Re(o), y = we(s), w = Re(s) === s, N = await (c.isRTL == null ? void 0 : c.isRTL(l.floating)), k = h || (w || !d ? [_t(s)] : hc(s)), _ = g !== "none";
      !h && _ && k.push(...yc(s, d, g, N));
      const E = [s, ...k], S = await dt(t, v), x = [];
      let D = ((r = a.flip) == null ? void 0 : r.overflows) || [];
      if (f && x.push(S[b]), p) {
        const $ = mc(o, i, N);
        x.push(S[$[0]], S[$[1]]);
      }
      if (D = [...D, {
        placement: o,
        overflows: x
      }], !x.every(($) => $ <= 0)) {
        var W, z;
        const $ = (((W = a.flip) == null ? void 0 : W.index) || 0) + 1, j = E[$];
        if (j && (!(p === "alignment" ? y !== we(j) : !1) || // We leave the current main axis only if every placement on that axis
        // overflows the main axis.
        D.every((C) => we(C.placement) === y ? C.overflows[0] > 0 : !0)))
          return {
            data: {
              index: $,
              overflows: D
            },
            reset: {
              placement: j
            }
          };
        let O = (z = D.filter((B) => B.overflows[0] <= 0).sort((B, C) => B.overflows[1] - C.overflows[1])[0]) == null ? void 0 : z.placement;
        if (!O)
          switch (m) {
            case "bestFit": {
              var V;
              const B = (V = D.filter((C) => {
                if (_) {
                  const q = we(C.placement);
                  return q === y || // Create a bias to the `y` side axis due to horizontal
                  // reading directions favoring greater width.
                  q === "y";
                }
                return !0;
              }).map((C) => [C.placement, C.overflows.filter((q) => q > 0).reduce((q, ae) => q + ae, 0)]).sort((C, q) => C[1] - q[1])[0]) == null ? void 0 : V[0];
              B && (O = B);
              break;
            }
            case "initialPlacement":
              O = s;
              break;
          }
        if (o !== O)
          return {
            reset: {
              placement: O
            }
          };
      }
      return {};
    }
  };
};
function hr(e, t) {
  return {
    top: e.top - t.height,
    right: e.right - t.width,
    bottom: e.bottom - t.height,
    left: e.left - t.width
  };
}
function gr(e) {
  return dc.some((t) => e[t] >= 0);
}
const Nc = function(e) {
  return e === void 0 && (e = {}), {
    name: "hide",
    options: e,
    async fn(t) {
      const {
        rects: n
      } = t, {
        strategy: r = "referenceHidden",
        ...o
      } = Ae(e, t);
      switch (r) {
        case "referenceHidden": {
          const a = await dt(t, {
            ...o,
            elementContext: "reference"
          }), i = hr(a, n.reference);
          return {
            data: {
              referenceHiddenOffsets: i,
              referenceHidden: gr(i)
            }
          };
        }
        case "escaped": {
          const a = await dt(t, {
            ...o,
            altBoundary: !0
          }), i = hr(a, n.floating);
          return {
            data: {
              escapedOffsets: i,
              escaped: gr(i)
            }
          };
        }
        default:
          return {};
      }
    }
  };
}, xo = /* @__PURE__ */ new Set(["left", "top"]);
async function kc(e, t) {
  const {
    placement: n,
    platform: r,
    elements: o
  } = e, a = await (r.isRTL == null ? void 0 : r.isRTL(o.floating)), i = Re(n), s = et(n), c = we(n) === "y", l = xo.has(i) ? -1 : 1, f = a && c ? -1 : 1, p = Ae(t, e);
  let {
    mainAxis: h,
    crossAxis: m,
    alignmentAxis: g
  } = typeof p == "number" ? {
    mainAxis: p,
    crossAxis: 0,
    alignmentAxis: null
  } : {
    mainAxis: p.mainAxis || 0,
    crossAxis: p.crossAxis || 0,
    alignmentAxis: p.alignmentAxis
  };
  return s && typeof g == "number" && (m = s === "end" ? g * -1 : g), c ? {
    x: m * f,
    y: h * l
  } : {
    x: h * l,
    y: m * f
  };
}
const Ec = function(e) {
  return e === void 0 && (e = 0), {
    name: "offset",
    options: e,
    async fn(t) {
      var n, r;
      const {
        x: o,
        y: a,
        placement: i,
        middlewareData: s
      } = t, c = await kc(t, e);
      return i === ((n = s.offset) == null ? void 0 : n.placement) && (r = s.arrow) != null && r.alignmentOffset ? {} : {
        x: o + c.x,
        y: a + c.y,
        data: {
          ...c,
          placement: i
        }
      };
    }
  };
}, Pc = function(e) {
  return e === void 0 && (e = {}), {
    name: "shift",
    options: e,
    async fn(t) {
      const {
        x: n,
        y: r,
        placement: o
      } = t, {
        mainAxis: a = !0,
        crossAxis: i = !1,
        limiter: s = {
          fn: (v) => {
            let {
              x: b,
              y
            } = v;
            return {
              x: b,
              y
            };
          }
        },
        ...c
      } = Ae(e, t), l = {
        x: n,
        y: r
      }, f = await dt(t, c), p = we(Re(o)), h = On(p);
      let m = l[h], g = l[p];
      if (a) {
        const v = h === "y" ? "top" : "left", b = h === "y" ? "bottom" : "right", y = m + f[v], w = m - f[b];
        m = vn(y, m, w);
      }
      if (i) {
        const v = p === "y" ? "top" : "left", b = p === "y" ? "bottom" : "right", y = g + f[v], w = g - f[b];
        g = vn(y, g, w);
      }
      const d = s.fn({
        ...t,
        [h]: m,
        [p]: g
      });
      return {
        ...d,
        data: {
          x: d.x - n,
          y: d.y - r,
          enabled: {
            [h]: a,
            [p]: i
          }
        }
      };
    }
  };
}, Ac = function(e) {
  return e === void 0 && (e = {}), {
    options: e,
    fn(t) {
      const {
        x: n,
        y: r,
        placement: o,
        rects: a,
        middlewareData: i
      } = t, {
        offset: s = 0,
        mainAxis: c = !0,
        crossAxis: l = !0
      } = Ae(e, t), f = {
        x: n,
        y: r
      }, p = we(o), h = On(p);
      let m = f[h], g = f[p];
      const d = Ae(s, t), v = typeof d == "number" ? {
        mainAxis: d,
        crossAxis: 0
      } : {
        mainAxis: 0,
        crossAxis: 0,
        ...d
      };
      if (c) {
        const w = h === "y" ? "height" : "width", N = a.reference[h] - a.floating[w] + v.mainAxis, k = a.reference[h] + a.reference[w] - v.mainAxis;
        m < N ? m = N : m > k && (m = k);
      }
      if (l) {
        var b, y;
        const w = h === "y" ? "width" : "height", N = xo.has(Re(o)), k = a.reference[p] - a.floating[w] + (N && ((b = i.offset) == null ? void 0 : b[p]) || 0) + (N ? 0 : v.crossAxis), _ = a.reference[p] + a.reference[w] + (N ? 0 : ((y = i.offset) == null ? void 0 : y[p]) || 0) - (N ? v.crossAxis : 0);
        g < k ? g = k : g > _ && (g = _);
      }
      return {
        [h]: m,
        [p]: g
      };
    }
  };
}, Rc = function(e) {
  return e === void 0 && (e = {}), {
    name: "size",
    options: e,
    async fn(t) {
      var n, r;
      const {
        placement: o,
        rects: a,
        platform: i,
        elements: s
      } = t, {
        apply: c = () => {
        },
        ...l
      } = Ae(e, t), f = await dt(t, l), p = Re(o), h = et(o), m = we(o) === "y", {
        width: g,
        height: d
      } = a.floating;
      let v, b;
      p === "top" || p === "bottom" ? (v = p, b = h === (await (i.isRTL == null ? void 0 : i.isRTL(s.floating)) ? "start" : "end") ? "left" : "right") : (b = p, v = h === "end" ? "top" : "bottom");
      const y = d - f.top - f.bottom, w = g - f.left - f.right, N = Ie(d - f[v], y), k = Ie(g - f[b], w), _ = !t.middlewareData.shift;
      let E = N, S = k;
      if ((n = t.middlewareData.shift) != null && n.enabled.x && (S = w), (r = t.middlewareData.shift) != null && r.enabled.y && (E = y), _ && !h) {
        const D = se(f.left, 0), W = se(f.right, 0), z = se(f.top, 0), V = se(f.bottom, 0);
        m ? S = g - 2 * (D !== 0 || W !== 0 ? D + W : se(f.left, f.right)) : E = d - 2 * (z !== 0 || V !== 0 ? z + V : se(f.top, f.bottom));
      }
      await c({
        ...t,
        availableWidth: S,
        availableHeight: E
      });
      const x = await i.getDimensions(s.floating);
      return g !== x.width || d !== x.height ? {
        reset: {
          rects: !0
        }
      } : {};
    }
  };
};
function $t() {
  return typeof window < "u";
}
function tt(e) {
  return So(e) ? (e.nodeName || "").toLowerCase() : "#document";
}
function le(e) {
  var t;
  return (e == null || (t = e.ownerDocument) == null ? void 0 : t.defaultView) || window;
}
function Ne(e) {
  var t;
  return (t = (So(e) ? e.ownerDocument : e.document) || window.document) == null ? void 0 : t.documentElement;
}
function So(e) {
  return $t() ? e instanceof Node || e instanceof le(e).Node : !1;
}
function he(e) {
  return $t() ? e instanceof Element || e instanceof le(e).Element : !1;
}
function Ce(e) {
  return $t() ? e instanceof HTMLElement || e instanceof le(e).HTMLElement : !1;
}
function vr(e) {
  return !$t() || typeof ShadowRoot > "u" ? !1 : e instanceof ShadowRoot || e instanceof le(e).ShadowRoot;
}
const Tc = /* @__PURE__ */ new Set(["inline", "contents"]);
function pt(e) {
  const {
    overflow: t,
    overflowX: n,
    overflowY: r,
    display: o
  } = ge(e);
  return /auto|scroll|overlay|hidden|clip/.test(t + r + n) && !Tc.has(o);
}
const _c = /* @__PURE__ */ new Set(["table", "td", "th"]);
function Oc(e) {
  return _c.has(tt(e));
}
const Ic = [":popover-open", ":modal"];
function Wt(e) {
  return Ic.some((t) => {
    try {
      return e.matches(t);
    } catch {
      return !1;
    }
  });
}
const Mc = ["transform", "translate", "scale", "rotate", "perspective"], Lc = ["transform", "translate", "scale", "rotate", "perspective", "filter"], Dc = ["paint", "layout", "strict", "content"];
function Ln(e) {
  const t = Dn(), n = he(e) ? ge(e) : e;
  return Mc.some((r) => n[r] ? n[r] !== "none" : !1) || (n.containerType ? n.containerType !== "normal" : !1) || !t && (n.backdropFilter ? n.backdropFilter !== "none" : !1) || !t && (n.filter ? n.filter !== "none" : !1) || Lc.some((r) => (n.willChange || "").includes(r)) || Dc.some((r) => (n.contain || "").includes(r));
}
function Fc(e) {
  let t = Me(e);
  for (; Ce(t) && !Xe(t); ) {
    if (Ln(t))
      return t;
    if (Wt(t))
      return null;
    t = Me(t);
  }
  return null;
}
function Dn() {
  return typeof CSS > "u" || !CSS.supports ? !1 : CSS.supports("-webkit-backdrop-filter", "none");
}
const zc = /* @__PURE__ */ new Set(["html", "body", "#document"]);
function Xe(e) {
  return zc.has(tt(e));
}
function ge(e) {
  return le(e).getComputedStyle(e);
}
function Vt(e) {
  return he(e) ? {
    scrollLeft: e.scrollLeft,
    scrollTop: e.scrollTop
  } : {
    scrollLeft: e.scrollX,
    scrollTop: e.scrollY
  };
}
function Me(e) {
  if (tt(e) === "html")
    return e;
  const t = (
    // Step into the shadow DOM of the parent of a slotted node.
    e.assignedSlot || // DOM Element detected.
    e.parentNode || // ShadowRoot detected.
    vr(e) && e.host || // Fallback.
    Ne(e)
  );
  return vr(t) ? t.host : t;
}
function Co(e) {
  const t = Me(e);
  return Xe(t) ? e.ownerDocument ? e.ownerDocument.body : e.body : Ce(t) && pt(t) ? t : Co(t);
}
function ut(e, t, n) {
  var r;
  t === void 0 && (t = []), n === void 0 && (n = !0);
  const o = Co(e), a = o === ((r = e.ownerDocument) == null ? void 0 : r.body), i = le(o);
  if (a) {
    const s = yn(i);
    return t.concat(i, i.visualViewport || [], pt(o) ? o : [], s && n ? ut(s) : []);
  }
  return t.concat(o, ut(o, [], n));
}
function yn(e) {
  return e.parent && Object.getPrototypeOf(e.parent) ? e.frameElement : null;
}
function No(e) {
  const t = ge(e);
  let n = parseFloat(t.width) || 0, r = parseFloat(t.height) || 0;
  const o = Ce(e), a = o ? e.offsetWidth : n, i = o ? e.offsetHeight : r, s = Tt(n) !== a || Tt(r) !== i;
  return s && (n = a, r = i), {
    width: n,
    height: r,
    $: s
  };
}
function Fn(e) {
  return he(e) ? e : e.contextElement;
}
function Ke(e) {
  const t = Fn(e);
  if (!Ce(t))
    return xe(1);
  const n = t.getBoundingClientRect(), {
    width: r,
    height: o,
    $: a
  } = No(t);
  let i = (a ? Tt(n.width) : n.width) / r, s = (a ? Tt(n.height) : n.height) / o;
  return (!i || !Number.isFinite(i)) && (i = 1), (!s || !Number.isFinite(s)) && (s = 1), {
    x: i,
    y: s
  };
}
const Bc = /* @__PURE__ */ xe(0);
function ko(e) {
  const t = le(e);
  return !Dn() || !t.visualViewport ? Bc : {
    x: t.visualViewport.offsetLeft,
    y: t.visualViewport.offsetTop
  };
}
function $c(e, t, n) {
  return t === void 0 && (t = !1), !n || t && n !== le(e) ? !1 : t;
}
function $e(e, t, n, r) {
  t === void 0 && (t = !1), n === void 0 && (n = !1);
  const o = e.getBoundingClientRect(), a = Fn(e);
  let i = xe(1);
  t && (r ? he(r) && (i = Ke(r)) : i = Ke(e));
  const s = $c(a, n, r) ? ko(a) : xe(0);
  let c = (o.left + s.x) / i.x, l = (o.top + s.y) / i.y, f = o.width / i.x, p = o.height / i.y;
  if (a) {
    const h = le(a), m = r && he(r) ? le(r) : r;
    let g = h, d = yn(g);
    for (; d && r && m !== g; ) {
      const v = Ke(d), b = d.getBoundingClientRect(), y = ge(d), w = b.left + (d.clientLeft + parseFloat(y.paddingLeft)) * v.x, N = b.top + (d.clientTop + parseFloat(y.paddingTop)) * v.y;
      c *= v.x, l *= v.y, f *= v.x, p *= v.y, c += w, l += N, g = le(d), d = yn(g);
    }
  }
  return Ot({
    width: f,
    height: p,
    x: c,
    y: l
  });
}
function Ht(e, t) {
  const n = Vt(e).scrollLeft;
  return t ? t.left + n : $e(Ne(e)).left + n;
}
function Eo(e, t) {
  const n = e.getBoundingClientRect(), r = n.left + t.scrollLeft - Ht(e, n), o = n.top + t.scrollTop;
  return {
    x: r,
    y: o
  };
}
function Wc(e) {
  let {
    elements: t,
    rect: n,
    offsetParent: r,
    strategy: o
  } = e;
  const a = o === "fixed", i = Ne(r), s = t ? Wt(t.floating) : !1;
  if (r === i || s && a)
    return n;
  let c = {
    scrollLeft: 0,
    scrollTop: 0
  }, l = xe(1);
  const f = xe(0), p = Ce(r);
  if ((p || !p && !a) && ((tt(r) !== "body" || pt(i)) && (c = Vt(r)), Ce(r))) {
    const m = $e(r);
    l = Ke(r), f.x = m.x + r.clientLeft, f.y = m.y + r.clientTop;
  }
  const h = i && !p && !a ? Eo(i, c) : xe(0);
  return {
    width: n.width * l.x,
    height: n.height * l.y,
    x: n.x * l.x - c.scrollLeft * l.x + f.x + h.x,
    y: n.y * l.y - c.scrollTop * l.y + f.y + h.y
  };
}
function Vc(e) {
  return Array.from(e.getClientRects());
}
function Hc(e) {
  const t = Ne(e), n = Vt(e), r = e.ownerDocument.body, o = se(t.scrollWidth, t.clientWidth, r.scrollWidth, r.clientWidth), a = se(t.scrollHeight, t.clientHeight, r.scrollHeight, r.clientHeight);
  let i = -n.scrollLeft + Ht(e);
  const s = -n.scrollTop;
  return ge(r).direction === "rtl" && (i += se(t.clientWidth, r.clientWidth) - o), {
    width: o,
    height: a,
    x: i,
    y: s
  };
}
const br = 25;
function jc(e, t) {
  const n = le(e), r = Ne(e), o = n.visualViewport;
  let a = r.clientWidth, i = r.clientHeight, s = 0, c = 0;
  if (o) {
    a = o.width, i = o.height;
    const f = Dn();
    (!f || f && t === "fixed") && (s = o.offsetLeft, c = o.offsetTop);
  }
  const l = Ht(r);
  if (l <= 0) {
    const f = r.ownerDocument, p = f.body, h = getComputedStyle(p), m = f.compatMode === "CSS1Compat" && parseFloat(h.marginLeft) + parseFloat(h.marginRight) || 0, g = Math.abs(r.clientWidth - p.clientWidth - m);
    g <= br && (a -= g);
  } else l <= br && (a += l);
  return {
    width: a,
    height: i,
    x: s,
    y: c
  };
}
const Gc = /* @__PURE__ */ new Set(["absolute", "fixed"]);
function Uc(e, t) {
  const n = $e(e, !0, t === "fixed"), r = n.top + e.clientTop, o = n.left + e.clientLeft, a = Ce(e) ? Ke(e) : xe(1), i = e.clientWidth * a.x, s = e.clientHeight * a.y, c = o * a.x, l = r * a.y;
  return {
    width: i,
    height: s,
    x: c,
    y: l
  };
}
function yr(e, t, n) {
  let r;
  if (t === "viewport")
    r = jc(e, n);
  else if (t === "document")
    r = Hc(Ne(e));
  else if (he(t))
    r = Uc(t, n);
  else {
    const o = ko(e);
    r = {
      x: t.x - o.x,
      y: t.y - o.y,
      width: t.width,
      height: t.height
    };
  }
  return Ot(r);
}
function Po(e, t) {
  const n = Me(e);
  return n === t || !he(n) || Xe(n) ? !1 : ge(n).position === "fixed" || Po(n, t);
}
function Kc(e, t) {
  const n = t.get(e);
  if (n)
    return n;
  let r = ut(e, [], !1).filter((s) => he(s) && tt(s) !== "body"), o = null;
  const a = ge(e).position === "fixed";
  let i = a ? Me(e) : e;
  for (; he(i) && !Xe(i); ) {
    const s = ge(i), c = Ln(i);
    !c && s.position === "fixed" && (o = null), (a ? !c && !o : !c && s.position === "static" && !!o && Gc.has(o.position) || pt(i) && !c && Po(e, i)) ? r = r.filter((f) => f !== i) : o = s, i = Me(i);
  }
  return t.set(e, r), r;
}
function qc(e) {
  let {
    element: t,
    boundary: n,
    rootBoundary: r,
    strategy: o
  } = e;
  const i = [...n === "clippingAncestors" ? Wt(t) ? [] : Kc(t, this._c) : [].concat(n), r], s = i[0], c = i.reduce((l, f) => {
    const p = yr(t, f, o);
    return l.top = se(p.top, l.top), l.right = Ie(p.right, l.right), l.bottom = Ie(p.bottom, l.bottom), l.left = se(p.left, l.left), l;
  }, yr(t, s, o));
  return {
    width: c.right - c.left,
    height: c.bottom - c.top,
    x: c.left,
    y: c.top
  };
}
function Yc(e) {
  const {
    width: t,
    height: n
  } = No(e);
  return {
    width: t,
    height: n
  };
}
function Xc(e, t, n) {
  const r = Ce(t), o = Ne(t), a = n === "fixed", i = $e(e, !0, a, t);
  let s = {
    scrollLeft: 0,
    scrollTop: 0
  };
  const c = xe(0);
  function l() {
    c.x = Ht(o);
  }
  if (r || !r && !a)
    if ((tt(t) !== "body" || pt(o)) && (s = Vt(t)), r) {
      const m = $e(t, !0, a, t);
      c.x = m.x + t.clientLeft, c.y = m.y + t.clientTop;
    } else o && l();
  a && !r && o && l();
  const f = o && !r && !a ? Eo(o, s) : xe(0), p = i.left + s.scrollLeft - c.x - f.x, h = i.top + s.scrollTop - c.y - f.y;
  return {
    x: p,
    y: h,
    width: i.width,
    height: i.height
  };
}
function on(e) {
  return ge(e).position === "static";
}
function wr(e, t) {
  if (!Ce(e) || ge(e).position === "fixed")
    return null;
  if (t)
    return t(e);
  let n = e.offsetParent;
  return Ne(e) === n && (n = n.ownerDocument.body), n;
}
function Ao(e, t) {
  const n = le(e);
  if (Wt(e))
    return n;
  if (!Ce(e)) {
    let o = Me(e);
    for (; o && !Xe(o); ) {
      if (he(o) && !on(o))
        return o;
      o = Me(o);
    }
    return n;
  }
  let r = wr(e, t);
  for (; r && Oc(r) && on(r); )
    r = wr(r, t);
  return r && Xe(r) && on(r) && !Ln(r) ? n : r || Fc(e) || n;
}
const Zc = async function(e) {
  const t = this.getOffsetParent || Ao, n = this.getDimensions, r = await n(e.floating);
  return {
    reference: Xc(e.reference, await t(e.floating), e.strategy),
    floating: {
      x: 0,
      y: 0,
      width: r.width,
      height: r.height
    }
  };
};
function Qc(e) {
  return ge(e).direction === "rtl";
}
const Jc = {
  convertOffsetParentRelativeRectToViewportRelativeRect: Wc,
  getDocumentElement: Ne,
  getClippingRect: qc,
  getOffsetParent: Ao,
  getElementRects: Zc,
  getClientRects: Vc,
  getDimensions: Yc,
  getScale: Ke,
  isElement: he,
  isRTL: Qc
};
function Ro(e, t) {
  return e.x === t.x && e.y === t.y && e.width === t.width && e.height === t.height;
}
function el(e, t) {
  let n = null, r;
  const o = Ne(e);
  function a() {
    var s;
    clearTimeout(r), (s = n) == null || s.disconnect(), n = null;
  }
  function i(s, c) {
    s === void 0 && (s = !1), c === void 0 && (c = 1), a();
    const l = e.getBoundingClientRect(), {
      left: f,
      top: p,
      width: h,
      height: m
    } = l;
    if (s || t(), !h || !m)
      return;
    const g = St(p), d = St(o.clientWidth - (f + h)), v = St(o.clientHeight - (p + m)), b = St(f), w = {
      rootMargin: -g + "px " + -d + "px " + -v + "px " + -b + "px",
      threshold: se(0, Ie(1, c)) || 1
    };
    let N = !0;
    function k(_) {
      const E = _[0].intersectionRatio;
      if (E !== c) {
        if (!N)
          return i();
        E ? i(!1, E) : r = setTimeout(() => {
          i(!1, 1e-7);
        }, 1e3);
      }
      E === 1 && !Ro(l, e.getBoundingClientRect()) && i(), N = !1;
    }
    try {
      n = new IntersectionObserver(k, {
        ...w,
        // Handle <iframe>s
        root: o.ownerDocument
      });
    } catch {
      n = new IntersectionObserver(k, w);
    }
    n.observe(e);
  }
  return i(!0), a;
}
function tl(e, t, n, r) {
  r === void 0 && (r = {});
  const {
    ancestorScroll: o = !0,
    ancestorResize: a = !0,
    elementResize: i = typeof ResizeObserver == "function",
    layoutShift: s = typeof IntersectionObserver == "function",
    animationFrame: c = !1
  } = r, l = Fn(e), f = o || a ? [...l ? ut(l) : [], ...ut(t)] : [];
  f.forEach((b) => {
    o && b.addEventListener("scroll", n, {
      passive: !0
    }), a && b.addEventListener("resize", n);
  });
  const p = l && s ? el(l, n) : null;
  let h = -1, m = null;
  i && (m = new ResizeObserver((b) => {
    let [y] = b;
    y && y.target === l && m && (m.unobserve(t), cancelAnimationFrame(h), h = requestAnimationFrame(() => {
      var w;
      (w = m) == null || w.observe(t);
    })), n();
  }), l && !c && m.observe(l), m.observe(t));
  let g, d = c ? $e(e) : null;
  c && v();
  function v() {
    const b = $e(e);
    d && !Ro(d, b) && n(), d = b, g = requestAnimationFrame(v);
  }
  return n(), () => {
    var b;
    f.forEach((y) => {
      o && y.removeEventListener("scroll", n), a && y.removeEventListener("resize", n);
    }), p?.(), (b = m) == null || b.disconnect(), m = null, c && cancelAnimationFrame(g);
  };
}
const nl = Ec, rl = Pc, ol = Cc, al = Rc, il = Nc, xr = Sc, sl = Ac, cl = (e, t, n) => {
  const r = /* @__PURE__ */ new Map(), o = {
    platform: Jc,
    ...n
  }, a = {
    ...o.platform,
    _c: r
  };
  return xc(e, t, {
    ...o,
    platform: a
  });
};
var ll = typeof document < "u", dl = function() {
}, Pt = ll ? Ft : dl;
function It(e, t) {
  if (e === t)
    return !0;
  if (typeof e != typeof t)
    return !1;
  if (typeof e == "function" && e.toString() === t.toString())
    return !0;
  let n, r, o;
  if (e && t && typeof e == "object") {
    if (Array.isArray(e)) {
      if (n = e.length, n !== t.length) return !1;
      for (r = n; r-- !== 0; )
        if (!It(e[r], t[r]))
          return !1;
      return !0;
    }
    if (o = Object.keys(e), n = o.length, n !== Object.keys(t).length)
      return !1;
    for (r = n; r-- !== 0; )
      if (!{}.hasOwnProperty.call(t, o[r]))
        return !1;
    for (r = n; r-- !== 0; ) {
      const a = o[r];
      if (!(a === "_owner" && e.$$typeof) && !It(e[a], t[a]))
        return !1;
    }
    return !0;
  }
  return e !== e && t !== t;
}
function To(e) {
  return typeof window > "u" ? 1 : (e.ownerDocument.defaultView || window).devicePixelRatio || 1;
}
function Sr(e, t) {
  const n = To(e);
  return Math.round(t * n) / n;
}
function an(e) {
  const t = L(e);
  return Pt(() => {
    t.current = e;
  }), t;
}
function ul(e) {
  e === void 0 && (e = {});
  const {
    placement: t = "bottom",
    strategy: n = "absolute",
    middleware: r = [],
    platform: o,
    elements: {
      reference: a,
      floating: i
    } = {},
    transform: s = !0,
    whileElementsMounted: c,
    open: l
  } = e, [f, p] = I({
    x: 0,
    y: 0,
    strategy: n,
    placement: t,
    middlewareData: {},
    isPositioned: !1
  }), [h, m] = I(r);
  It(h, r) || m(r);
  const [g, d] = I(null), [v, b] = I(null), y = G((C) => {
    C !== _.current && (_.current = C, d(C));
  }, []), w = G((C) => {
    C !== E.current && (E.current = C, b(C));
  }, []), N = a || g, k = i || v, _ = L(null), E = L(null), S = L(f), x = c != null, D = an(c), W = an(o), z = an(l), V = G(() => {
    if (!_.current || !E.current)
      return;
    const C = {
      placement: t,
      strategy: n,
      middleware: h
    };
    W.current && (C.platform = W.current), cl(_.current, E.current, C).then((q) => {
      const ae = {
        ...q,
        // The floating element's position may be recomputed while it's closed
        // but still mounted (such as when transitioning out). To ensure
        // `isPositioned` will be `false` initially on the next open, avoid
        // setting it to `true` when `open === false` (must be specified).
        isPositioned: z.current !== !1
      };
      $.current && !It(S.current, ae) && (S.current = ae, Gr(() => {
        p(ae);
      }));
    });
  }, [h, t, n, W, z]);
  Pt(() => {
    l === !1 && S.current.isPositioned && (S.current.isPositioned = !1, p((C) => ({
      ...C,
      isPositioned: !1
    })));
  }, [l]);
  const $ = L(!1);
  Pt(() => ($.current = !0, () => {
    $.current = !1;
  }), []), Pt(() => {
    if (N && (_.current = N), k && (E.current = k), N && k) {
      if (D.current)
        return D.current(N, k, V);
      V();
    }
  }, [N, k, V, D, x]);
  const j = fe(() => ({
    reference: _,
    floating: E,
    setReference: y,
    setFloating: w
  }), [y, w]), O = fe(() => ({
    reference: N,
    floating: k
  }), [N, k]), B = fe(() => {
    const C = {
      position: n,
      left: 0,
      top: 0
    };
    if (!O.floating)
      return C;
    const q = Sr(O.floating, f.x), ae = Sr(O.floating, f.y);
    return s ? {
      ...C,
      transform: "translate(" + q + "px, " + ae + "px)",
      ...To(O.floating) >= 1.5 && {
        willChange: "transform"
      }
    } : {
      position: n,
      left: q,
      top: ae
    };
  }, [n, s, O.floating, f.x, f.y]);
  return fe(() => ({
    ...f,
    update: V,
    refs: j,
    elements: O,
    floatingStyles: B
  }), [f, V, j, O, B]);
}
const fl = (e) => {
  function t(n) {
    return {}.hasOwnProperty.call(n, "current");
  }
  return {
    name: "arrow",
    options: e,
    fn(n) {
      const {
        element: r,
        padding: o
      } = typeof e == "function" ? e(n) : e;
      return r && t(r) ? r.current != null ? xr({
        element: r.current,
        padding: o
      }).fn(n) : {} : r ? xr({
        element: r,
        padding: o
      }).fn(n) : {};
    }
  };
}, pl = (e, t) => ({
  ...nl(e),
  options: [e, t]
}), ml = (e, t) => ({
  ...rl(e),
  options: [e, t]
}), hl = (e, t) => ({
  ...sl(e),
  options: [e, t]
}), gl = (e, t) => ({
  ...ol(e),
  options: [e, t]
}), vl = (e, t) => ({
  ...al(e),
  options: [e, t]
}), bl = (e, t) => ({
  ...il(e),
  options: [e, t]
}), yl = (e, t) => ({
  ...fl(e),
  options: [e, t]
});
var wl = "Arrow", _o = M((e, t) => {
  const { children: n, width: r = 10, height: o = 5, ...a } = e;
  return /* @__PURE__ */ u(
    X.svg,
    {
      ...a,
      ref: t,
      width: r,
      height: o,
      viewBox: "0 0 30 10",
      preserveAspectRatio: "none",
      children: e.asChild ? n : /* @__PURE__ */ u("polygon", { points: "0,0 30,0 15,10" })
    }
  );
});
_o.displayName = wl;
var xl = _o, zn = "Popper", [Oo, Io] = Ve(zn), [Sl, Mo] = Oo(zn), Lo = (e) => {
  const { __scopePopper: t, children: n } = e, [r, o] = I(null);
  return /* @__PURE__ */ u(Sl, { scope: t, anchor: r, onAnchorChange: o, children: n });
};
Lo.displayName = zn;
var Do = "PopperAnchor", Fo = M(
  (e, t) => {
    const { __scopePopper: n, virtualRef: r, ...o } = e, a = Mo(Do, n), i = L(null), s = ee(t, i);
    return H(() => {
      a.onAnchorChange(r?.current || i.current);
    }), r ? null : /* @__PURE__ */ u(X.div, { ...o, ref: s });
  }
);
Fo.displayName = Do;
var Bn = "PopperContent", [Cl, Nl] = Oo(Bn), zo = M(
  (e, t) => {
    const {
      __scopePopper: n,
      side: r = "bottom",
      sideOffset: o = 0,
      align: a = "center",
      alignOffset: i = 0,
      arrowPadding: s = 0,
      avoidCollisions: c = !0,
      collisionBoundary: l = [],
      collisionPadding: f = 0,
      sticky: p = "partial",
      hideWhenDetached: h = !1,
      updatePositionStrategy: m = "optimized",
      onPlaced: g,
      ...d
    } = e, v = Mo(Bn, n), [b, y] = I(null), w = ee(t, (A) => y(A)), [N, k] = I(null), _ = An(N), E = _?.width ?? 0, S = _?.height ?? 0, x = r + (a !== "center" ? "-" + a : ""), D = typeof f == "number" ? f : { top: 0, right: 0, bottom: 0, left: 0, ...f }, W = Array.isArray(l) ? l : [l], z = W.length > 0, V = {
      padding: D,
      boundary: W.filter(El),
      // with `strategy: 'fixed'`, this is the only way to get it to respect boundaries
      altBoundary: z
    }, { refs: $, floatingStyles: j, placement: O, isPositioned: B, middlewareData: C } = ul({
      // default to `fixed` strategy so users don't have to pick and we also avoid focus scroll issues
      strategy: "fixed",
      placement: x,
      whileElementsMounted: (...A) => tl(...A, {
        animationFrame: m === "always"
      }),
      elements: {
        reference: v.anchor
      },
      middleware: [
        pl({ mainAxis: o + S, alignmentAxis: i }),
        c && ml({
          mainAxis: !0,
          crossAxis: !1,
          limiter: p === "partial" ? hl() : void 0,
          ...V
        }),
        c && gl({ ...V }),
        vl({
          ...V,
          apply: ({ elements: A, rects: Z, availableWidth: ne, availableHeight: U }) => {
            const { width: Y, height: Q } = Z.reference, ue = A.floating.style;
            ue.setProperty("--radix-popper-available-width", `${ne}px`), ue.setProperty("--radix-popper-available-height", `${U}px`), ue.setProperty("--radix-popper-anchor-width", `${Y}px`), ue.setProperty("--radix-popper-anchor-height", `${Q}px`);
          }
        }),
        N && yl({ element: N, padding: s }),
        Pl({ arrowWidth: E, arrowHeight: S }),
        h && bl({ strategy: "referenceHidden", ...V })
      ]
    }), [q, ae] = Wo(O), ve = Se(g);
    ie(() => {
      B && ve?.();
    }, [B, ve]);
    const ke = C.arrow?.x, te = C.arrow?.y, J = C.arrow?.centerOffset !== 0, [pe, be] = I();
    return ie(() => {
      b && be(window.getComputedStyle(b).zIndex);
    }, [b]), /* @__PURE__ */ u(
      "div",
      {
        ref: $.setFloating,
        "data-radix-popper-content-wrapper": "",
        style: {
          ...j,
          transform: B ? j.transform : "translate(0, -200%)",
          // keep off the page when measuring
          minWidth: "max-content",
          zIndex: pe,
          "--radix-popper-transform-origin": [
            C.transformOrigin?.x,
            C.transformOrigin?.y
          ].join(" "),
          // hide the content if using the hide middleware and should be hidden
          // set visibility to hidden and disable pointer events so the UI behaves
          // as if the PopperContent isn't there at all
          ...C.hide?.referenceHidden && {
            visibility: "hidden",
            pointerEvents: "none"
          }
        },
        dir: e.dir,
        children: /* @__PURE__ */ u(
          Cl,
          {
            scope: n,
            placedSide: q,
            onArrowChange: k,
            arrowX: ke,
            arrowY: te,
            shouldHideArrow: J,
            children: /* @__PURE__ */ u(
              X.div,
              {
                "data-side": q,
                "data-align": ae,
                ...d,
                ref: w,
                style: {
                  ...d.style,
                  // if the PopperContent hasn't been placed yet (not all measurements done)
                  // we prevent animations so that users's animation don't kick in too early referring wrong sides
                  animation: B ? void 0 : "none"
                }
              }
            )
          }
        )
      }
    );
  }
);
zo.displayName = Bn;
var Bo = "PopperArrow", kl = {
  top: "bottom",
  right: "left",
  bottom: "top",
  left: "right"
}, $o = M(function(t, n) {
  const { __scopePopper: r, ...o } = t, a = Nl(Bo, r), i = kl[a.placedSide];
  return (
    // we have to use an extra wrapper because `ResizeObserver` (used by `useSize`)
    // doesn't report size as we'd expect on SVG elements.
    // it reports their bounding box which is effectively the largest path inside the SVG.
    /* @__PURE__ */ u(
      "span",
      {
        ref: a.onArrowChange,
        style: {
          position: "absolute",
          left: a.arrowX,
          top: a.arrowY,
          [i]: 0,
          transformOrigin: {
            top: "",
            right: "0 0",
            bottom: "center 0",
            left: "100% 0"
          }[a.placedSide],
          transform: {
            top: "translateY(100%)",
            right: "translateY(50%) rotate(90deg) translateX(-50%)",
            bottom: "rotate(180deg)",
            left: "translateY(50%) rotate(-90deg) translateX(50%)"
          }[a.placedSide],
          visibility: a.shouldHideArrow ? "hidden" : void 0
        },
        children: /* @__PURE__ */ u(
          xl,
          {
            ...o,
            ref: n,
            style: {
              ...o.style,
              // ensures the element can be measured correctly (mostly for if SVG)
              display: "block"
            }
          }
        )
      }
    )
  );
});
$o.displayName = Bo;
function El(e) {
  return e !== null;
}
var Pl = (e) => ({
  name: "transformOrigin",
  options: e,
  fn(t) {
    const { placement: n, rects: r, middlewareData: o } = t, i = o.arrow?.centerOffset !== 0, s = i ? 0 : e.arrowWidth, c = i ? 0 : e.arrowHeight, [l, f] = Wo(n), p = { start: "0%", center: "50%", end: "100%" }[f], h = (o.arrow?.x ?? 0) + s / 2, m = (o.arrow?.y ?? 0) + c / 2;
    let g = "", d = "";
    return l === "bottom" ? (g = i ? p : `${h}px`, d = `${-c}px`) : l === "top" ? (g = i ? p : `${h}px`, d = `${r.floating.height + c}px`) : l === "right" ? (g = `${-c}px`, d = i ? p : `${m}px`) : l === "left" && (g = `${r.floating.width + c}px`, d = i ? p : `${m}px`), { data: { x: g, y: d } };
  }
});
function Wo(e) {
  const [t, n = "center"] = e.split("-");
  return [t, n];
}
var Al = Lo, Rl = Fo, Tl = zo, _l = $o, Ol = "Portal", Vo = M((e, t) => {
  const { container: n, ...r } = e, [o, a] = I(!1);
  ie(() => a(!0), []);
  const i = n || o && globalThis?.document?.body;
  return i ? Vi.createPortal(/* @__PURE__ */ u(X.div, { ...r, ref: t }), i) : null;
});
Vo.displayName = Ol;
var Il = "VisuallyHidden", Ho = M(
  (e, t) => /* @__PURE__ */ u(
    X.span,
    {
      ...e,
      ref: t,
      style: {
        // See: https://github.com/twbs/bootstrap/blob/main/scss/mixins/_visually-hidden.scss
        position: "absolute",
        border: 0,
        width: 1,
        height: 1,
        padding: 0,
        margin: -1,
        overflow: "hidden",
        clip: "rect(0, 0, 0, 0)",
        whiteSpace: "nowrap",
        wordWrap: "normal",
        ...e.style
      }
    }
  )
);
Ho.displayName = Il;
var Ml = function(e) {
  if (typeof document > "u")
    return null;
  var t = Array.isArray(e) ? e[0] : e;
  return t.ownerDocument.body;
}, je = /* @__PURE__ */ new WeakMap(), Ct = /* @__PURE__ */ new WeakMap(), Nt = {}, sn = 0, jo = function(e) {
  return e && (e.host || jo(e.parentNode));
}, Ll = function(e, t) {
  return t.map(function(n) {
    if (e.contains(n))
      return n;
    var r = jo(n);
    return r && e.contains(r) ? r : (console.error("aria-hidden", n, "in not contained inside", e, ". Doing nothing"), null);
  }).filter(function(n) {
    return !!n;
  });
}, Dl = function(e, t, n, r) {
  var o = Ll(t, Array.isArray(e) ? e : [e]);
  Nt[n] || (Nt[n] = /* @__PURE__ */ new WeakMap());
  var a = Nt[n], i = [], s = /* @__PURE__ */ new Set(), c = new Set(o), l = function(p) {
    !p || s.has(p) || (s.add(p), l(p.parentNode));
  };
  o.forEach(l);
  var f = function(p) {
    !p || c.has(p) || Array.prototype.forEach.call(p.children, function(h) {
      if (s.has(h))
        f(h);
      else
        try {
          var m = h.getAttribute(r), g = m !== null && m !== "false", d = (je.get(h) || 0) + 1, v = (a.get(h) || 0) + 1;
          je.set(h, d), a.set(h, v), i.push(h), d === 1 && g && Ct.set(h, !0), v === 1 && h.setAttribute(n, "true"), g || h.setAttribute(r, "true");
        } catch (b) {
          console.error("aria-hidden: cannot operate on ", h, b);
        }
    });
  };
  return f(t), s.clear(), sn++, function() {
    i.forEach(function(p) {
      var h = je.get(p) - 1, m = a.get(p) - 1;
      je.set(p, h), a.set(p, m), h || (Ct.has(p) || p.removeAttribute(r), Ct.delete(p)), m || p.removeAttribute(n);
    }), sn--, sn || (je = /* @__PURE__ */ new WeakMap(), je = /* @__PURE__ */ new WeakMap(), Ct = /* @__PURE__ */ new WeakMap(), Nt = {});
  };
}, Fl = function(e, t, n) {
  n === void 0 && (n = "data-aria-hidden");
  var r = Array.from(Array.isArray(e) ? e : [e]), o = Ml(e);
  return o ? (r.push.apply(r, Array.from(o.querySelectorAll("[aria-live], script"))), Dl(r, o, n, "aria-hidden")) : function() {
    return null;
  };
}, ye = function() {
  return ye = Object.assign || function(t) {
    for (var n, r = 1, o = arguments.length; r < o; r++) {
      n = arguments[r];
      for (var a in n) Object.prototype.hasOwnProperty.call(n, a) && (t[a] = n[a]);
    }
    return t;
  }, ye.apply(this, arguments);
};
function Go(e, t) {
  var n = {};
  for (var r in e) Object.prototype.hasOwnProperty.call(e, r) && t.indexOf(r) < 0 && (n[r] = e[r]);
  if (e != null && typeof Object.getOwnPropertySymbols == "function")
    for (var o = 0, r = Object.getOwnPropertySymbols(e); o < r.length; o++)
      t.indexOf(r[o]) < 0 && Object.prototype.propertyIsEnumerable.call(e, r[o]) && (n[r[o]] = e[r[o]]);
  return n;
}
function zl(e, t, n) {
  if (n || arguments.length === 2) for (var r = 0, o = t.length, a; r < o; r++)
    (a || !(r in t)) && (a || (a = Array.prototype.slice.call(t, 0, r)), a[r] = t[r]);
  return e.concat(a || Array.prototype.slice.call(t));
}
var At = "right-scroll-bar-position", Rt = "width-before-scroll-bar", Bl = "with-scroll-bars-hidden", $l = "--removed-body-scroll-bar-size";
function cn(e, t) {
  return typeof e == "function" ? e(t) : e && (e.current = t), e;
}
function Wl(e, t) {
  var n = I(function() {
    return {
      // value
      value: e,
      // last callback
      callback: t,
      // "memoized" public interface
      facade: {
        get current() {
          return n.value;
        },
        set current(r) {
          var o = n.value;
          o !== r && (n.value = r, n.callback(r, o));
        }
      }
    };
  })[0];
  return n.callback = t, n.facade;
}
var Vl = typeof window < "u" ? Ft : H, Cr = /* @__PURE__ */ new WeakMap();
function Hl(e, t) {
  var n = Wl(null, function(r) {
    return e.forEach(function(o) {
      return cn(o, r);
    });
  });
  return Vl(function() {
    var r = Cr.get(n);
    if (r) {
      var o = new Set(r), a = new Set(e), i = n.current;
      o.forEach(function(s) {
        a.has(s) || cn(s, null);
      }), a.forEach(function(s) {
        o.has(s) || cn(s, i);
      });
    }
    Cr.set(n, e);
  }, [e]), n;
}
function jl(e) {
  return e;
}
function Gl(e, t) {
  t === void 0 && (t = jl);
  var n = [], r = !1, o = {
    read: function() {
      if (r)
        throw new Error("Sidecar: could not `read` from an `assigned` medium. `read` could be used only with `useMedium`.");
      return n.length ? n[n.length - 1] : e;
    },
    useMedium: function(a) {
      var i = t(a, r);
      return n.push(i), function() {
        n = n.filter(function(s) {
          return s !== i;
        });
      };
    },
    assignSyncMedium: function(a) {
      for (r = !0; n.length; ) {
        var i = n;
        n = [], i.forEach(a);
      }
      n = {
        push: function(s) {
          return a(s);
        },
        filter: function() {
          return n;
        }
      };
    },
    assignMedium: function(a) {
      r = !0;
      var i = [];
      if (n.length) {
        var s = n;
        n = [], s.forEach(a), i = n;
      }
      var c = function() {
        var f = i;
        i = [], f.forEach(a);
      }, l = function() {
        return Promise.resolve().then(c);
      };
      l(), n = {
        push: function(f) {
          i.push(f), l();
        },
        filter: function(f) {
          return i = i.filter(f), n;
        }
      };
    }
  };
  return o;
}
function Ul(e) {
  e === void 0 && (e = {});
  var t = Gl(null);
  return t.options = ye({ async: !0, ssr: !1 }, e), t;
}
var Uo = function(e) {
  var t = e.sideCar, n = Go(e, ["sideCar"]);
  if (!t)
    throw new Error("Sidecar: please provide `sideCar` property to import the right car");
  var r = t.read();
  if (!r)
    throw new Error("Sidecar medium not found");
  return ce(r, ye({}, n));
};
Uo.isSideCarExport = !0;
function Kl(e, t) {
  return e.useMedium(t), Uo;
}
var Ko = Ul(), ln = function() {
}, jt = M(function(e, t) {
  var n = L(null), r = I({
    onScrollCapture: ln,
    onWheelCapture: ln,
    onTouchMoveCapture: ln
  }), o = r[0], a = r[1], i = e.forwardProps, s = e.children, c = e.className, l = e.removeScrollBar, f = e.enabled, p = e.shards, h = e.sideCar, m = e.noRelative, g = e.noIsolation, d = e.inert, v = e.allowPinchZoom, b = e.as, y = b === void 0 ? "div" : b, w = e.gapMode, N = Go(e, ["forwardProps", "children", "className", "removeScrollBar", "enabled", "shards", "sideCar", "noRelative", "noIsolation", "inert", "allowPinchZoom", "as", "gapMode"]), k = h, _ = Hl([n, t]), E = ye(ye({}, N), o);
  return ce(
    Dt,
    null,
    f && ce(k, { sideCar: Ko, removeScrollBar: l, shards: p, noRelative: m, noIsolation: g, inert: d, setCallbacks: a, allowPinchZoom: !!v, lockRef: n, gapMode: w }),
    i ? Ze(Pe.only(s), ye(ye({}, E), { ref: _ })) : ce(y, ye({}, E, { className: c, ref: _ }), s)
  );
});
jt.defaultProps = {
  enabled: !0,
  removeScrollBar: !0,
  inert: !1
};
jt.classNames = {
  fullWidth: Rt,
  zeroRight: At
};
var ql = function() {
  if (typeof __webpack_nonce__ < "u")
    return __webpack_nonce__;
};
function Yl() {
  if (!document)
    return null;
  var e = document.createElement("style");
  e.type = "text/css";
  var t = ql();
  return t && e.setAttribute("nonce", t), e;
}
function Xl(e, t) {
  e.styleSheet ? e.styleSheet.cssText = t : e.appendChild(document.createTextNode(t));
}
function Zl(e) {
  var t = document.head || document.getElementsByTagName("head")[0];
  t.appendChild(e);
}
var Ql = function() {
  var e = 0, t = null;
  return {
    add: function(n) {
      e == 0 && (t = Yl()) && (Xl(t, n), Zl(t)), e++;
    },
    remove: function() {
      e--, !e && t && (t.parentNode && t.parentNode.removeChild(t), t = null);
    }
  };
}, Jl = function() {
  var e = Ql();
  return function(t, n) {
    H(function() {
      return e.add(t), function() {
        e.remove();
      };
    }, [t && n]);
  };
}, qo = function() {
  var e = Jl(), t = function(n) {
    var r = n.styles, o = n.dynamic;
    return e(r, o), null;
  };
  return t;
}, ed = {
  left: 0,
  top: 0,
  right: 0,
  gap: 0
}, dn = function(e) {
  return parseInt(e || "", 10) || 0;
}, td = function(e) {
  var t = window.getComputedStyle(document.body), n = t[e === "padding" ? "paddingLeft" : "marginLeft"], r = t[e === "padding" ? "paddingTop" : "marginTop"], o = t[e === "padding" ? "paddingRight" : "marginRight"];
  return [dn(n), dn(r), dn(o)];
}, nd = function(e) {
  if (e === void 0 && (e = "margin"), typeof window > "u")
    return ed;
  var t = td(e), n = document.documentElement.clientWidth, r = window.innerWidth;
  return {
    left: t[0],
    top: t[1],
    right: t[2],
    gap: Math.max(0, r - n + t[2] - t[0])
  };
}, rd = qo(), qe = "data-scroll-locked", od = function(e, t, n, r) {
  var o = e.left, a = e.top, i = e.right, s = e.gap;
  return n === void 0 && (n = "margin"), `
  .`.concat(Bl, ` {
   overflow: hidden `).concat(r, `;
   padding-right: `).concat(s, "px ").concat(r, `;
  }
  body[`).concat(qe, `] {
    overflow: hidden `).concat(r, `;
    overscroll-behavior: contain;
    `).concat([
    t && "position: relative ".concat(r, ";"),
    n === "margin" && `
    padding-left: `.concat(o, `px;
    padding-top: `).concat(a, `px;
    padding-right: `).concat(i, `px;
    margin-left:0;
    margin-top:0;
    margin-right: `).concat(s, "px ").concat(r, `;
    `),
    n === "padding" && "padding-right: ".concat(s, "px ").concat(r, ";")
  ].filter(Boolean).join(""), `
  }
  
  .`).concat(At, ` {
    right: `).concat(s, "px ").concat(r, `;
  }
  
  .`).concat(Rt, ` {
    margin-right: `).concat(s, "px ").concat(r, `;
  }
  
  .`).concat(At, " .").concat(At, ` {
    right: 0 `).concat(r, `;
  }
  
  .`).concat(Rt, " .").concat(Rt, ` {
    margin-right: 0 `).concat(r, `;
  }
  
  body[`).concat(qe, `] {
    `).concat($l, ": ").concat(s, `px;
  }
`);
}, Nr = function() {
  var e = parseInt(document.body.getAttribute(qe) || "0", 10);
  return isFinite(e) ? e : 0;
}, ad = function() {
  H(function() {
    return document.body.setAttribute(qe, (Nr() + 1).toString()), function() {
      var e = Nr() - 1;
      e <= 0 ? document.body.removeAttribute(qe) : document.body.setAttribute(qe, e.toString());
    };
  }, []);
}, id = function(e) {
  var t = e.noRelative, n = e.noImportant, r = e.gapMode, o = r === void 0 ? "margin" : r;
  ad();
  var a = fe(function() {
    return nd(o);
  }, [o]);
  return ce(rd, { styles: od(a, !t, o, n ? "" : "!important") });
}, wn = !1;
if (typeof window < "u")
  try {
    var kt = Object.defineProperty({}, "passive", {
      get: function() {
        return wn = !0, !0;
      }
    });
    window.addEventListener("test", kt, kt), window.removeEventListener("test", kt, kt);
  } catch {
    wn = !1;
  }
var Ge = wn ? { passive: !1 } : !1, sd = function(e) {
  return e.tagName === "TEXTAREA";
}, Yo = function(e, t) {
  if (!(e instanceof Element))
    return !1;
  var n = window.getComputedStyle(e);
  return (
    // not-not-scrollable
    n[t] !== "hidden" && // contains scroll inside self
    !(n.overflowY === n.overflowX && !sd(e) && n[t] === "visible")
  );
}, cd = function(e) {
  return Yo(e, "overflowY");
}, ld = function(e) {
  return Yo(e, "overflowX");
}, kr = function(e, t) {
  var n = t.ownerDocument, r = t;
  do {
    typeof ShadowRoot < "u" && r instanceof ShadowRoot && (r = r.host);
    var o = Xo(e, r);
    if (o) {
      var a = Zo(e, r), i = a[1], s = a[2];
      if (i > s)
        return !0;
    }
    r = r.parentNode;
  } while (r && r !== n.body);
  return !1;
}, dd = function(e) {
  var t = e.scrollTop, n = e.scrollHeight, r = e.clientHeight;
  return [
    t,
    n,
    r
  ];
}, ud = function(e) {
  var t = e.scrollLeft, n = e.scrollWidth, r = e.clientWidth;
  return [
    t,
    n,
    r
  ];
}, Xo = function(e, t) {
  return e === "v" ? cd(t) : ld(t);
}, Zo = function(e, t) {
  return e === "v" ? dd(t) : ud(t);
}, fd = function(e, t) {
  return e === "h" && t === "rtl" ? -1 : 1;
}, pd = function(e, t, n, r, o) {
  var a = fd(e, window.getComputedStyle(t).direction), i = a * r, s = n.target, c = t.contains(s), l = !1, f = i > 0, p = 0, h = 0;
  do {
    if (!s)
      break;
    var m = Zo(e, s), g = m[0], d = m[1], v = m[2], b = d - v - a * g;
    (g || b) && Xo(e, s) && (p += b, h += g);
    var y = s.parentNode;
    s = y && y.nodeType === Node.DOCUMENT_FRAGMENT_NODE ? y.host : y;
  } while (
    // portaled content
    !c && s !== document.body || // self content
    c && (t.contains(s) || t === s)
  );
  return (f && Math.abs(p) < 1 || !f && Math.abs(h) < 1) && (l = !0), l;
}, Et = function(e) {
  return "changedTouches" in e ? [e.changedTouches[0].clientX, e.changedTouches[0].clientY] : [0, 0];
}, Er = function(e) {
  return [e.deltaX, e.deltaY];
}, Pr = function(e) {
  return e && "current" in e ? e.current : e;
}, md = function(e, t) {
  return e[0] === t[0] && e[1] === t[1];
}, hd = function(e) {
  return `
  .block-interactivity-`.concat(e, ` {pointer-events: none;}
  .allow-interactivity-`).concat(e, ` {pointer-events: all;}
`);
}, gd = 0, Ue = [];
function vd(e) {
  var t = L([]), n = L([0, 0]), r = L(), o = I(gd++)[0], a = I(qo)[0], i = L(e);
  H(function() {
    i.current = e;
  }, [e]), H(function() {
    if (e.inert) {
      document.body.classList.add("block-interactivity-".concat(o));
      var d = zl([e.lockRef.current], (e.shards || []).map(Pr), !0).filter(Boolean);
      return d.forEach(function(v) {
        return v.classList.add("allow-interactivity-".concat(o));
      }), function() {
        document.body.classList.remove("block-interactivity-".concat(o)), d.forEach(function(v) {
          return v.classList.remove("allow-interactivity-".concat(o));
        });
      };
    }
  }, [e.inert, e.lockRef.current, e.shards]);
  var s = G(function(d, v) {
    if ("touches" in d && d.touches.length === 2 || d.type === "wheel" && d.ctrlKey)
      return !i.current.allowPinchZoom;
    var b = Et(d), y = n.current, w = "deltaX" in d ? d.deltaX : y[0] - b[0], N = "deltaY" in d ? d.deltaY : y[1] - b[1], k, _ = d.target, E = Math.abs(w) > Math.abs(N) ? "h" : "v";
    if ("touches" in d && E === "h" && _.type === "range")
      return !1;
    var S = kr(E, _);
    if (!S)
      return !0;
    if (S ? k = E : (k = E === "v" ? "h" : "v", S = kr(E, _)), !S)
      return !1;
    if (!r.current && "changedTouches" in d && (w || N) && (r.current = k), !k)
      return !0;
    var x = r.current || k;
    return pd(x, v, d, x === "h" ? w : N);
  }, []), c = G(function(d) {
    var v = d;
    if (!(!Ue.length || Ue[Ue.length - 1] !== a)) {
      var b = "deltaY" in v ? Er(v) : Et(v), y = t.current.filter(function(k) {
        return k.name === v.type && (k.target === v.target || v.target === k.shadowParent) && md(k.delta, b);
      })[0];
      if (y && y.should) {
        v.cancelable && v.preventDefault();
        return;
      }
      if (!y) {
        var w = (i.current.shards || []).map(Pr).filter(Boolean).filter(function(k) {
          return k.contains(v.target);
        }), N = w.length > 0 ? s(v, w[0]) : !i.current.noIsolation;
        N && v.cancelable && v.preventDefault();
      }
    }
  }, []), l = G(function(d, v, b, y) {
    var w = { name: d, delta: v, target: b, should: y, shadowParent: bd(b) };
    t.current.push(w), setTimeout(function() {
      t.current = t.current.filter(function(N) {
        return N !== w;
      });
    }, 1);
  }, []), f = G(function(d) {
    n.current = Et(d), r.current = void 0;
  }, []), p = G(function(d) {
    l(d.type, Er(d), d.target, s(d, e.lockRef.current));
  }, []), h = G(function(d) {
    l(d.type, Et(d), d.target, s(d, e.lockRef.current));
  }, []);
  H(function() {
    return Ue.push(a), e.setCallbacks({
      onScrollCapture: p,
      onWheelCapture: p,
      onTouchMoveCapture: h
    }), document.addEventListener("wheel", c, Ge), document.addEventListener("touchmove", c, Ge), document.addEventListener("touchstart", f, Ge), function() {
      Ue = Ue.filter(function(d) {
        return d !== a;
      }), document.removeEventListener("wheel", c, Ge), document.removeEventListener("touchmove", c, Ge), document.removeEventListener("touchstart", f, Ge);
    };
  }, []);
  var m = e.removeScrollBar, g = e.inert;
  return ce(
    Dt,
    null,
    g ? ce(a, { styles: hd(o) }) : null,
    m ? ce(id, { noRelative: e.noRelative, gapMode: e.gapMode }) : null
  );
}
function bd(e) {
  for (var t = null; e !== null; )
    e instanceof ShadowRoot && (t = e.host, e = e.host), e = e.parentNode;
  return t;
}
const yd = Kl(Ko, vd);
var Qo = M(function(e, t) {
  return ce(jt, ye({}, e, { ref: t, sideCar: yd }));
});
Qo.classNames = jt.classNames;
var wd = [" ", "Enter", "ArrowUp", "ArrowDown"], xd = [" ", "Enter"], mt = "Select", [Gt, Ut, Sd] = Kr(mt), [nt] = Ve(mt, [
  Sd,
  Io
]), Kt = Io(), [Cd, Le] = nt(mt), [Nd, kd] = nt(mt), Jo = (e) => {
  const {
    __scopeSelect: t,
    children: n,
    open: r,
    defaultOpen: o,
    onOpenChange: a,
    value: i,
    defaultValue: s,
    onValueChange: c,
    dir: l,
    name: f,
    autoComplete: p,
    disabled: h,
    required: m,
    form: g
  } = e, d = Kt(t), [v, b] = I(null), [y, w] = I(null), [N, k] = I(!1), _ = Pn(l), [E = !1, S] = lt({
    prop: r,
    defaultProp: o,
    onChange: a
  }), [x, D] = lt({
    prop: i,
    defaultProp: s,
    onChange: c
  }), W = L(null), z = v ? g || !!v.closest("form") : !0, [V, $] = I(/* @__PURE__ */ new Set()), j = Array.from(V).map((O) => O.props.value).join(";");
  return /* @__PURE__ */ u(Al, { ...d, children: /* @__PURE__ */ P(
    Cd,
    {
      required: m,
      scope: t,
      trigger: v,
      onTriggerChange: b,
      valueNode: y,
      onValueNodeChange: w,
      valueNodeHasChildren: N,
      onValueNodeHasChildrenChange: k,
      contentId: zt(),
      value: x,
      onValueChange: D,
      open: E,
      onOpenChange: S,
      dir: _,
      triggerPointerDownPosRef: W,
      disabled: h,
      children: [
        /* @__PURE__ */ u(Gt.Provider, { scope: t, children: /* @__PURE__ */ u(
          Nd,
          {
            scope: e.__scopeSelect,
            onNativeOptionAdd: G((O) => {
              $((B) => new Set(B).add(O));
            }, []),
            onNativeOptionRemove: G((O) => {
              $((B) => {
                const C = new Set(B);
                return C.delete(O), C;
              });
            }, []),
            children: n
          }
        ) }),
        z ? /* @__PURE__ */ P(
          Sa,
          {
            "aria-hidden": !0,
            required: m,
            tabIndex: -1,
            name: f,
            autoComplete: p,
            value: x,
            onChange: (O) => D(O.target.value),
            disabled: h,
            form: g,
            children: [
              x === void 0 ? /* @__PURE__ */ u("option", { value: "" }) : null,
              Array.from(V)
            ]
          },
          j
        ) : null
      ]
    }
  ) });
};
Jo.displayName = mt;
var ea = "SelectTrigger", ta = M(
  (e, t) => {
    const { __scopeSelect: n, disabled: r = !1, ...o } = e, a = Kt(n), i = Le(ea, n), s = i.disabled || r, c = ee(t, i.onTriggerChange), l = Ut(n), f = L("touch"), [p, h, m] = Ca((d) => {
      const v = l().filter((w) => !w.disabled), b = v.find((w) => w.value === i.value), y = Na(v, d, b);
      y !== void 0 && i.onValueChange(y.value);
    }), g = (d) => {
      s || (i.onOpenChange(!0), m()), d && (i.triggerPointerDownPosRef.current = {
        x: Math.round(d.pageX),
        y: Math.round(d.pageY)
      });
    };
    return /* @__PURE__ */ u(Rl, { asChild: !0, ...a, children: /* @__PURE__ */ u(
      X.button,
      {
        type: "button",
        role: "combobox",
        "aria-controls": i.contentId,
        "aria-expanded": i.open,
        "aria-required": i.required,
        "aria-autocomplete": "none",
        dir: i.dir,
        "data-state": i.open ? "open" : "closed",
        disabled: s,
        "data-disabled": s ? "" : void 0,
        "data-placeholder": xa(i.value) ? "" : void 0,
        ...o,
        ref: c,
        onClick: K(o.onClick, (d) => {
          d.currentTarget.focus(), f.current !== "mouse" && g(d);
        }),
        onPointerDown: K(o.onPointerDown, (d) => {
          f.current = d.pointerType;
          const v = d.target;
          v.hasPointerCapture(d.pointerId) && v.releasePointerCapture(d.pointerId), d.button === 0 && d.ctrlKey === !1 && d.pointerType === "mouse" && (g(d), d.preventDefault());
        }),
        onKeyDown: K(o.onKeyDown, (d) => {
          const v = p.current !== "";
          !(d.ctrlKey || d.altKey || d.metaKey) && d.key.length === 1 && h(d.key), !(v && d.key === " ") && wd.includes(d.key) && (g(), d.preventDefault());
        })
      }
    ) });
  }
);
ta.displayName = ea;
var na = "SelectValue", ra = M(
  (e, t) => {
    const { __scopeSelect: n, className: r, style: o, children: a, placeholder: i = "", ...s } = e, c = Le(na, n), { onValueNodeHasChildrenChange: l } = c, f = a !== void 0, p = ee(t, c.onValueNodeChange);
    return ie(() => {
      l(f);
    }, [l, f]), /* @__PURE__ */ u(
      X.span,
      {
        ...s,
        ref: p,
        style: { pointerEvents: "none" },
        children: xa(c.value) ? /* @__PURE__ */ u(Lt, { children: i }) : a
      }
    );
  }
);
ra.displayName = na;
var Ed = "SelectIcon", oa = M(
  (e, t) => {
    const { __scopeSelect: n, children: r, ...o } = e;
    return /* @__PURE__ */ u(X.span, { "aria-hidden": !0, ...o, ref: t, children: r || "▼" });
  }
);
oa.displayName = Ed;
var Pd = "SelectPortal", aa = (e) => /* @__PURE__ */ u(Vo, { asChild: !0, ...e });
aa.displayName = Pd;
var We = "SelectContent", ia = M(
  (e, t) => {
    const n = Le(We, e.__scopeSelect), [r, o] = I();
    if (ie(() => {
      o(new DocumentFragment());
    }, []), !n.open) {
      const a = r;
      return a ? jr(
        /* @__PURE__ */ u(sa, { scope: e.__scopeSelect, children: /* @__PURE__ */ u(Gt.Slot, { scope: e.__scopeSelect, children: /* @__PURE__ */ u("div", { children: e.children }) }) }),
        a
      ) : null;
    }
    return /* @__PURE__ */ u(ca, { ...e, ref: t });
  }
);
ia.displayName = We;
var me = 10, [sa, De] = nt(We), Ad = "SelectContentImpl", ca = M(
  (e, t) => {
    const {
      __scopeSelect: n,
      position: r = "item-aligned",
      onCloseAutoFocus: o,
      onEscapeKeyDown: a,
      onPointerDownOutside: i,
      //
      // PopperContent props
      side: s,
      sideOffset: c,
      align: l,
      alignOffset: f,
      arrowPadding: p,
      collisionBoundary: h,
      collisionPadding: m,
      sticky: g,
      hideWhenDetached: d,
      avoidCollisions: v,
      //
      ...b
    } = e, y = Le(We, n), [w, N] = I(null), [k, _] = I(null), E = ee(t, (A) => N(A)), [S, x] = I(null), [D, W] = I(
      null
    ), z = Ut(n), [V, $] = I(!1), j = L(!1);
    H(() => {
      if (w) return Fl(w);
    }, [w]), nc();
    const O = G(
      (A) => {
        const [Z, ...ne] = z().map((Q) => Q.ref.current), [U] = ne.slice(-1), Y = document.activeElement;
        for (const Q of A)
          if (Q === Y || (Q?.scrollIntoView({ block: "nearest" }), Q === Z && k && (k.scrollTop = 0), Q === U && k && (k.scrollTop = k.scrollHeight), Q?.focus(), document.activeElement !== Y)) return;
      },
      [z, k]
    ), B = G(
      () => O([S, w]),
      [O, S, w]
    );
    H(() => {
      V && B();
    }, [V, B]);
    const { onOpenChange: C, triggerPointerDownPosRef: q } = y;
    H(() => {
      if (w) {
        let A = { x: 0, y: 0 };
        const Z = (U) => {
          A = {
            x: Math.abs(Math.round(U.pageX) - (q.current?.x ?? 0)),
            y: Math.abs(Math.round(U.pageY) - (q.current?.y ?? 0))
          };
        }, ne = (U) => {
          A.x <= 10 && A.y <= 10 ? U.preventDefault() : w.contains(U.target) || C(!1), document.removeEventListener("pointermove", Z), q.current = null;
        };
        return q.current !== null && (document.addEventListener("pointermove", Z), document.addEventListener("pointerup", ne, { capture: !0, once: !0 })), () => {
          document.removeEventListener("pointermove", Z), document.removeEventListener("pointerup", ne, { capture: !0 });
        };
      }
    }, [w, C, q]), H(() => {
      const A = () => C(!1);
      return window.addEventListener("blur", A), window.addEventListener("resize", A), () => {
        window.removeEventListener("blur", A), window.removeEventListener("resize", A);
      };
    }, [C]);
    const [ae, ve] = Ca((A) => {
      const Z = z().filter((Y) => !Y.disabled), ne = Z.find((Y) => Y.ref.current === document.activeElement), U = Na(Z, A, ne);
      U && setTimeout(() => U.ref.current.focus());
    }), ke = G(
      (A, Z, ne) => {
        const U = !j.current && !ne;
        (y.value !== void 0 && y.value === Z || U) && (x(A), U && (j.current = !0));
      },
      [y.value]
    ), te = G(() => w?.focus(), [w]), J = G(
      (A, Z, ne) => {
        const U = !j.current && !ne;
        (y.value !== void 0 && y.value === Z || U) && W(A);
      },
      [y.value]
    ), pe = r === "popper" ? xn : la, be = pe === xn ? {
      side: s,
      sideOffset: c,
      align: l,
      alignOffset: f,
      arrowPadding: p,
      collisionBoundary: h,
      collisionPadding: m,
      sticky: g,
      hideWhenDetached: d,
      avoidCollisions: v
    } : {};
    return /* @__PURE__ */ u(
      sa,
      {
        scope: n,
        content: w,
        viewport: k,
        onViewportChange: _,
        itemRefCallback: ke,
        selectedItem: S,
        onItemLeave: te,
        itemTextRefCallback: J,
        focusSelectedItem: B,
        selectedItemText: D,
        position: r,
        isPositioned: V,
        searchRef: ae,
        children: /* @__PURE__ */ u(Qo, { as: Ye, allowPinchZoom: !0, children: /* @__PURE__ */ u(
          bo,
          {
            asChild: !0,
            trapped: y.open,
            onMountAutoFocus: (A) => {
              A.preventDefault();
            },
            onUnmountAutoFocus: K(o, (A) => {
              y.trigger?.focus({ preventScroll: !0 }), A.preventDefault();
            }),
            children: /* @__PURE__ */ u(
              go,
              {
                asChild: !0,
                disableOutsidePointerEvents: !0,
                onEscapeKeyDown: a,
                onPointerDownOutside: i,
                onFocusOutside: (A) => A.preventDefault(),
                onDismiss: () => y.onOpenChange(!1),
                children: /* @__PURE__ */ u(
                  pe,
                  {
                    role: "listbox",
                    id: y.contentId,
                    "data-state": y.open ? "open" : "closed",
                    dir: y.dir,
                    onContextMenu: (A) => A.preventDefault(),
                    ...b,
                    ...be,
                    onPlaced: () => $(!0),
                    ref: E,
                    style: {
                      // flex layout so we can place the scroll buttons properly
                      display: "flex",
                      flexDirection: "column",
                      // reset the outline by default as the content MAY get focused
                      outline: "none",
                      ...b.style
                    },
                    onKeyDown: K(b.onKeyDown, (A) => {
                      const Z = A.ctrlKey || A.altKey || A.metaKey;
                      if (A.key === "Tab" && A.preventDefault(), !Z && A.key.length === 1 && ve(A.key), ["ArrowUp", "ArrowDown", "Home", "End"].includes(A.key)) {
                        let U = z().filter((Y) => !Y.disabled).map((Y) => Y.ref.current);
                        if (["ArrowUp", "End"].includes(A.key) && (U = U.slice().reverse()), ["ArrowUp", "ArrowDown"].includes(A.key)) {
                          const Y = A.target, Q = U.indexOf(Y);
                          U = U.slice(Q + 1);
                        }
                        setTimeout(() => O(U)), A.preventDefault();
                      }
                    })
                  }
                )
              }
            )
          }
        ) })
      }
    );
  }
);
ca.displayName = Ad;
var Rd = "SelectItemAlignedPosition", la = M((e, t) => {
  const { __scopeSelect: n, onPlaced: r, ...o } = e, a = Le(We, n), i = De(We, n), [s, c] = I(null), [l, f] = I(null), p = ee(t, (E) => f(E)), h = Ut(n), m = L(!1), g = L(!0), { viewport: d, selectedItem: v, selectedItemText: b, focusSelectedItem: y } = i, w = G(() => {
    if (a.trigger && a.valueNode && s && l && d && v && b) {
      const E = a.trigger.getBoundingClientRect(), S = l.getBoundingClientRect(), x = a.valueNode.getBoundingClientRect(), D = b.getBoundingClientRect();
      if (a.dir !== "rtl") {
        const Y = D.left - S.left, Q = x.left - Y, ue = E.left - Q, Fe = E.width + ue, qt = Math.max(Fe, S.width), Yt = window.innerWidth - me, Xt = or(Q, [
          me,
          // Prevents the content from going off the starting edge of the
          // viewport. It may still go off the ending edge, but this can be
          // controlled by the user since they may want to manage overflow in a
          // specific way.
          // https://github.com/radix-ui/primitives/issues/2049
          Math.max(me, Yt - qt)
        ]);
        s.style.minWidth = Fe + "px", s.style.left = Xt + "px";
      } else {
        const Y = S.right - D.right, Q = window.innerWidth - x.right - Y, ue = window.innerWidth - E.right - Q, Fe = E.width + ue, qt = Math.max(Fe, S.width), Yt = window.innerWidth - me, Xt = or(Q, [
          me,
          Math.max(me, Yt - qt)
        ]);
        s.style.minWidth = Fe + "px", s.style.right = Xt + "px";
      }
      const W = h(), z = window.innerHeight - me * 2, V = d.scrollHeight, $ = window.getComputedStyle(l), j = parseInt($.borderTopWidth, 10), O = parseInt($.paddingTop, 10), B = parseInt($.borderBottomWidth, 10), C = parseInt($.paddingBottom, 10), q = j + O + V + C + B, ae = Math.min(v.offsetHeight * 5, q), ve = window.getComputedStyle(d), ke = parseInt(ve.paddingTop, 10), te = parseInt(ve.paddingBottom, 10), J = E.top + E.height / 2 - me, pe = z - J, be = v.offsetHeight / 2, A = v.offsetTop + be, Z = j + O + A, ne = q - Z;
      if (Z <= J) {
        const Y = W.length > 0 && v === W[W.length - 1].ref.current;
        s.style.bottom = "0px";
        const Q = l.clientHeight - d.offsetTop - d.offsetHeight, ue = Math.max(
          pe,
          be + // viewport might have padding bottom, include it to avoid a scrollable viewport
          (Y ? te : 0) + Q + B
        ), Fe = Z + ue;
        s.style.height = Fe + "px";
      } else {
        const Y = W.length > 0 && v === W[0].ref.current;
        s.style.top = "0px";
        const ue = Math.max(
          J,
          j + d.offsetTop + // viewport might have padding top, include it to avoid a scrollable viewport
          (Y ? ke : 0) + be
        ) + ne;
        s.style.height = ue + "px", d.scrollTop = Z - J + d.offsetTop;
      }
      s.style.margin = `${me}px 0`, s.style.minHeight = ae + "px", s.style.maxHeight = z + "px", r?.(), requestAnimationFrame(() => m.current = !0);
    }
  }, [
    h,
    a.trigger,
    a.valueNode,
    s,
    l,
    d,
    v,
    b,
    a.dir,
    r
  ]);
  ie(() => w(), [w]);
  const [N, k] = I();
  ie(() => {
    l && k(window.getComputedStyle(l).zIndex);
  }, [l]);
  const _ = G(
    (E) => {
      E && g.current === !0 && (w(), y?.(), g.current = !1);
    },
    [w, y]
  );
  return /* @__PURE__ */ u(
    _d,
    {
      scope: n,
      contentWrapper: s,
      shouldExpandOnScrollRef: m,
      onScrollButtonChange: _,
      children: /* @__PURE__ */ u(
        "div",
        {
          ref: c,
          style: {
            display: "flex",
            flexDirection: "column",
            position: "fixed",
            zIndex: N
          },
          children: /* @__PURE__ */ u(
            X.div,
            {
              ...o,
              ref: p,
              style: {
                // When we get the height of the content, it includes borders. If we were to set
                // the height without having `boxSizing: 'border-box'` it would be too big.
                boxSizing: "border-box",
                // We need to ensure the content doesn't get taller than the wrapper
                maxHeight: "100%",
                ...o.style
              }
            }
          )
        }
      )
    }
  );
});
la.displayName = Rd;
var Td = "SelectPopperPosition", xn = M((e, t) => {
  const {
    __scopeSelect: n,
    align: r = "start",
    collisionPadding: o = me,
    ...a
  } = e, i = Kt(n);
  return /* @__PURE__ */ u(
    Tl,
    {
      ...i,
      ...a,
      ref: t,
      align: r,
      collisionPadding: o,
      style: {
        // Ensure border-box for floating-ui calculations
        boxSizing: "border-box",
        ...a.style,
        "--radix-select-content-transform-origin": "var(--radix-popper-transform-origin)",
        "--radix-select-content-available-width": "var(--radix-popper-available-width)",
        "--radix-select-content-available-height": "var(--radix-popper-available-height)",
        "--radix-select-trigger-width": "var(--radix-popper-anchor-width)",
        "--radix-select-trigger-height": "var(--radix-popper-anchor-height)"
      }
    }
  );
});
xn.displayName = Td;
var [_d, $n] = nt(We, {}), Sn = "SelectViewport", da = M(
  (e, t) => {
    const { __scopeSelect: n, nonce: r, ...o } = e, a = De(Sn, n), i = $n(Sn, n), s = ee(t, a.onViewportChange), c = L(0);
    return /* @__PURE__ */ P(Lt, { children: [
      /* @__PURE__ */ u(
        "style",
        {
          dangerouslySetInnerHTML: {
            __html: "[data-radix-select-viewport]{scrollbar-width:none;-ms-overflow-style:none;-webkit-overflow-scrolling:touch;}[data-radix-select-viewport]::-webkit-scrollbar{display:none}"
          },
          nonce: r
        }
      ),
      /* @__PURE__ */ u(Gt.Slot, { scope: n, children: /* @__PURE__ */ u(
        X.div,
        {
          "data-radix-select-viewport": "",
          role: "presentation",
          ...o,
          ref: s,
          style: {
            // we use position: 'relative' here on the `viewport` so that when we call
            // `selectedItem.offsetTop` in calculations, the offset is relative to the viewport
            // (independent of the scrollUpButton).
            position: "relative",
            flex: 1,
            // Viewport should only be scrollable in the vertical direction.
            // This won't work in vertical writing modes, so we'll need to
            // revisit this if/when that is supported
            // https://developer.chrome.com/blog/vertical-form-controls
            overflow: "hidden auto",
            ...o.style
          },
          onScroll: K(o.onScroll, (l) => {
            const f = l.currentTarget, { contentWrapper: p, shouldExpandOnScrollRef: h } = i;
            if (h?.current && p) {
              const m = Math.abs(c.current - f.scrollTop);
              if (m > 0) {
                const g = window.innerHeight - me * 2, d = parseFloat(p.style.minHeight), v = parseFloat(p.style.height), b = Math.max(d, v);
                if (b < g) {
                  const y = b + m, w = Math.min(g, y), N = y - w;
                  p.style.height = w + "px", p.style.bottom === "0px" && (f.scrollTop = N > 0 ? N : 0, p.style.justifyContent = "flex-end");
                }
              }
            }
            c.current = f.scrollTop;
          })
        }
      ) })
    ] });
  }
);
da.displayName = Sn;
var ua = "SelectGroup", [Od, Id] = nt(ua), Md = M(
  (e, t) => {
    const { __scopeSelect: n, ...r } = e, o = zt();
    return /* @__PURE__ */ u(Od, { scope: n, id: o, children: /* @__PURE__ */ u(X.div, { role: "group", "aria-labelledby": o, ...r, ref: t }) });
  }
);
Md.displayName = ua;
var fa = "SelectLabel", Ld = M(
  (e, t) => {
    const { __scopeSelect: n, ...r } = e, o = Id(fa, n);
    return /* @__PURE__ */ u(X.div, { id: o.id, ...r, ref: t });
  }
);
Ld.displayName = fa;
var Mt = "SelectItem", [Dd, pa] = nt(Mt), ma = M(
  (e, t) => {
    const {
      __scopeSelect: n,
      value: r,
      disabled: o = !1,
      textValue: a,
      ...i
    } = e, s = Le(Mt, n), c = De(Mt, n), l = s.value === r, [f, p] = I(a ?? ""), [h, m] = I(!1), g = ee(
      t,
      (y) => c.itemRefCallback?.(y, r, o)
    ), d = zt(), v = L("touch"), b = () => {
      o || (s.onValueChange(r), s.onOpenChange(!1));
    };
    if (r === "")
      throw new Error(
        "A <Select.Item /> must have a value prop that is not an empty string. This is because the Select value can be set to an empty string to clear the selection and show the placeholder."
      );
    return /* @__PURE__ */ u(
      Dd,
      {
        scope: n,
        value: r,
        disabled: o,
        textId: d,
        isSelected: l,
        onItemTextChange: G((y) => {
          p((w) => w || (y?.textContent ?? "").trim());
        }, []),
        children: /* @__PURE__ */ u(
          Gt.ItemSlot,
          {
            scope: n,
            value: r,
            disabled: o,
            textValue: f,
            children: /* @__PURE__ */ u(
              X.div,
              {
                role: "option",
                "aria-labelledby": d,
                "data-highlighted": h ? "" : void 0,
                "aria-selected": l && h,
                "data-state": l ? "checked" : "unchecked",
                "aria-disabled": o || void 0,
                "data-disabled": o ? "" : void 0,
                tabIndex: o ? void 0 : -1,
                ...i,
                ref: g,
                onFocus: K(i.onFocus, () => m(!0)),
                onBlur: K(i.onBlur, () => m(!1)),
                onClick: K(i.onClick, () => {
                  v.current !== "mouse" && b();
                }),
                onPointerUp: K(i.onPointerUp, () => {
                  v.current === "mouse" && b();
                }),
                onPointerDown: K(i.onPointerDown, (y) => {
                  v.current = y.pointerType;
                }),
                onPointerMove: K(i.onPointerMove, (y) => {
                  v.current = y.pointerType, o ? c.onItemLeave?.() : v.current === "mouse" && y.currentTarget.focus({ preventScroll: !0 });
                }),
                onPointerLeave: K(i.onPointerLeave, (y) => {
                  y.currentTarget === document.activeElement && c.onItemLeave?.();
                }),
                onKeyDown: K(i.onKeyDown, (y) => {
                  c.searchRef?.current !== "" && y.key === " " || (xd.includes(y.key) && b(), y.key === " " && y.preventDefault());
                })
              }
            )
          }
        )
      }
    );
  }
);
ma.displayName = Mt;
var it = "SelectItemText", ha = M(
  (e, t) => {
    const { __scopeSelect: n, className: r, style: o, ...a } = e, i = Le(it, n), s = De(it, n), c = pa(it, n), l = kd(it, n), [f, p] = I(null), h = ee(
      t,
      (b) => p(b),
      c.onItemTextChange,
      (b) => s.itemTextRefCallback?.(b, c.value, c.disabled)
    ), m = f?.textContent, g = fe(
      () => /* @__PURE__ */ u("option", { value: c.value, disabled: c.disabled, children: m }, c.value),
      [c.disabled, c.value, m]
    ), { onNativeOptionAdd: d, onNativeOptionRemove: v } = l;
    return ie(() => (d(g), () => v(g)), [d, v, g]), /* @__PURE__ */ P(Lt, { children: [
      /* @__PURE__ */ u(X.span, { id: c.textId, ...a, ref: h }),
      c.isSelected && i.valueNode && !i.valueNodeHasChildren ? jr(a.children, i.valueNode) : null
    ] });
  }
);
ha.displayName = it;
var ga = "SelectItemIndicator", va = M(
  (e, t) => {
    const { __scopeSelect: n, ...r } = e;
    return pa(ga, n).isSelected ? /* @__PURE__ */ u(X.span, { "aria-hidden": !0, ...r, ref: t }) : null;
  }
);
va.displayName = ga;
var Cn = "SelectScrollUpButton", ba = M((e, t) => {
  const n = De(Cn, e.__scopeSelect), r = $n(Cn, e.__scopeSelect), [o, a] = I(!1), i = ee(t, r.onScrollButtonChange);
  return ie(() => {
    if (n.viewport && n.isPositioned) {
      let s = function() {
        const l = c.scrollTop > 0;
        a(l);
      };
      const c = n.viewport;
      return s(), c.addEventListener("scroll", s), () => c.removeEventListener("scroll", s);
    }
  }, [n.viewport, n.isPositioned]), o ? /* @__PURE__ */ u(
    wa,
    {
      ...e,
      ref: i,
      onAutoScroll: () => {
        const { viewport: s, selectedItem: c } = n;
        s && c && (s.scrollTop = s.scrollTop - c.offsetHeight);
      }
    }
  ) : null;
});
ba.displayName = Cn;
var Nn = "SelectScrollDownButton", ya = M((e, t) => {
  const n = De(Nn, e.__scopeSelect), r = $n(Nn, e.__scopeSelect), [o, a] = I(!1), i = ee(t, r.onScrollButtonChange);
  return ie(() => {
    if (n.viewport && n.isPositioned) {
      let s = function() {
        const l = c.scrollHeight - c.clientHeight, f = Math.ceil(c.scrollTop) < l;
        a(f);
      };
      const c = n.viewport;
      return s(), c.addEventListener("scroll", s), () => c.removeEventListener("scroll", s);
    }
  }, [n.viewport, n.isPositioned]), o ? /* @__PURE__ */ u(
    wa,
    {
      ...e,
      ref: i,
      onAutoScroll: () => {
        const { viewport: s, selectedItem: c } = n;
        s && c && (s.scrollTop = s.scrollTop + c.offsetHeight);
      }
    }
  ) : null;
});
ya.displayName = Nn;
var wa = M((e, t) => {
  const { __scopeSelect: n, onAutoScroll: r, ...o } = e, a = De("SelectScrollButton", n), i = L(null), s = Ut(n), c = G(() => {
    i.current !== null && (window.clearInterval(i.current), i.current = null);
  }, []);
  return H(() => () => c(), [c]), ie(() => {
    s().find((f) => f.ref.current === document.activeElement)?.ref.current?.scrollIntoView({ block: "nearest" });
  }, [s]), /* @__PURE__ */ u(
    X.div,
    {
      "aria-hidden": !0,
      ...o,
      ref: t,
      style: { flexShrink: 0, ...o.style },
      onPointerDown: K(o.onPointerDown, () => {
        i.current === null && (i.current = window.setInterval(r, 50));
      }),
      onPointerMove: K(o.onPointerMove, () => {
        a.onItemLeave?.(), i.current === null && (i.current = window.setInterval(r, 50));
      }),
      onPointerLeave: K(o.onPointerLeave, () => {
        c();
      })
    }
  );
}), Fd = "SelectSeparator", zd = M(
  (e, t) => {
    const { __scopeSelect: n, ...r } = e;
    return /* @__PURE__ */ u(X.div, { "aria-hidden": !0, ...r, ref: t });
  }
);
zd.displayName = Fd;
var kn = "SelectArrow", Bd = M(
  (e, t) => {
    const { __scopeSelect: n, ...r } = e, o = Kt(n), a = Le(kn, n), i = De(kn, n);
    return a.open && i.position === "popper" ? /* @__PURE__ */ u(_l, { ...o, ...r, ref: t }) : null;
  }
);
Bd.displayName = kn;
function xa(e) {
  return e === "" || e === void 0;
}
var Sa = M(
  (e, t) => {
    const { value: n, ...r } = e, o = L(null), a = ee(t, o), i = Rn(n);
    return H(() => {
      const s = o.current, c = window.HTMLSelectElement.prototype, f = Object.getOwnPropertyDescriptor(
        c,
        "value"
      ).set;
      if (i !== n && f) {
        const p = new Event("change", { bubbles: !0 });
        f.call(s, n), s.dispatchEvent(p);
      }
    }, [i, n]), /* @__PURE__ */ u(Ho, { asChild: !0, children: /* @__PURE__ */ u("select", { ...r, ref: a, defaultValue: n }) });
  }
);
Sa.displayName = "BubbleSelect";
function Ca(e) {
  const t = Se(e), n = L(""), r = L(0), o = G(
    (i) => {
      const s = n.current + i;
      t(s), (function c(l) {
        n.current = l, window.clearTimeout(r.current), l !== "" && (r.current = window.setTimeout(() => c(""), 1e3));
      })(s);
    },
    [t]
  ), a = G(() => {
    n.current = "", window.clearTimeout(r.current);
  }, []);
  return H(() => () => window.clearTimeout(r.current), []), [n, o, a];
}
function Na(e, t, n) {
  const o = t.length > 1 && Array.from(t).every((l) => l === t[0]) ? t[0] : t, a = n ? e.indexOf(n) : -1;
  let i = $d(e, Math.max(a, 0));
  o.length === 1 && (i = i.filter((l) => l !== n));
  const c = i.find(
    (l) => l.textValue.toLowerCase().startsWith(o.toLowerCase())
  );
  return c !== n ? c : void 0;
}
function $d(e, t) {
  return e.map((n, r) => e[(t + r) % e.length]);
}
var Wd = Jo, Vd = ta, Hd = ra, jd = oa, Gd = aa, Ud = ia, Kd = da, qd = ma, Yd = ha, Xd = va, Zd = ba, Qd = ya;
function Jd({
  ...e
}) {
  return /* @__PURE__ */ u(Wd, { "data-slot": "select", ...e });
}
function eu({
  ...e
}) {
  return /* @__PURE__ */ u(Hd, { "data-slot": "select-value", ...e });
}
function tu({
  className: e,
  size: t = "default",
  children: n,
  ...r
}) {
  return /* @__PURE__ */ P(
    Vd,
    {
      "data-slot": "select-trigger",
      "data-size": t,
      className: oe(
        "border-input data-[placeholder]:text-muted-foreground [&_svg:not([class*='text-'])]:text-muted-foreground focus-visible:border-ring focus-visible:ring-ring/50 aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 aria-invalid:border-destructive dark:bg-input/30 dark:hover:bg-input/50 flex w-full items-center justify-between gap-2 rounded-md border bg-input-background px-3 py-2 text-sm whitespace-nowrap transition-[color,box-shadow] outline-none focus-visible:ring-[3px] disabled:cursor-not-allowed disabled:opacity-50 data-[size=default]:h-9 data-[size=sm]:h-8 *:data-[slot=select-value]:line-clamp-1 *:data-[slot=select-value]:flex *:data-[slot=select-value]:items-center *:data-[slot=select-value]:gap-2 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4",
        e
      ),
      ...r,
      children: [
        n,
        /* @__PURE__ */ u(jd, { asChild: !0, children: /* @__PURE__ */ u(mo, { className: "size-4 opacity-50" }) })
      ]
    }
  );
}
function nu({
  className: e,
  children: t,
  position: n = "popper",
  ...r
}) {
  return /* @__PURE__ */ u(Gd, { children: /* @__PURE__ */ P(
    Ud,
    {
      "data-slot": "select-content",
      className: oe(
        "bg-popover text-popover-foreground data-[state=open]:animate-in data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-[state=open]:fade-in-0 data-[state=closed]:zoom-out-95 data-[state=open]:zoom-in-95 data-[side=bottom]:slide-in-from-top-2 data-[side=left]:slide-in-from-right-2 data-[side=right]:slide-in-from-left-2 data-[side=top]:slide-in-from-bottom-2 relative z-50 max-h-(--radix-select-content-available-height) min-w-[8rem] origin-(--radix-select-content-transform-origin) overflow-x-hidden overflow-y-auto rounded-md border shadow-md",
        n === "popper" && "data-[side=bottom]:translate-y-1 data-[side=left]:-translate-x-1 data-[side=right]:translate-x-1 data-[side=top]:-translate-y-1",
        e
      ),
      position: n,
      ...r,
      children: [
        /* @__PURE__ */ u(ou, {}),
        /* @__PURE__ */ u(
          Kd,
          {
            className: oe(
              "p-1",
              n === "popper" && "h-[var(--radix-select-trigger-height)] w-full min-w-[var(--radix-select-trigger-width)] scroll-my-1"
            ),
            children: t
          }
        ),
        /* @__PURE__ */ u(au, {})
      ]
    }
  ) });
}
function ru({
  className: e,
  children: t,
  ...n
}) {
  return /* @__PURE__ */ P(
    qd,
    {
      "data-slot": "select-item",
      className: oe(
        "focus:bg-accent focus:text-accent-foreground [&_svg:not([class*='text-'])]:text-muted-foreground relative flex w-full cursor-default items-center gap-2 rounded-sm py-1.5 pr-8 pl-2 text-sm outline-hidden select-none data-[disabled]:pointer-events-none data-[disabled]:opacity-50 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4 *:[span]:last:flex *:[span]:last:items-center *:[span]:last:gap-2",
        e
      ),
      ...n,
      children: [
        /* @__PURE__ */ u("span", { className: "absolute right-2 flex size-3.5 items-center justify-center", children: /* @__PURE__ */ u(Xd, { children: /* @__PURE__ */ u(Ts, { className: "size-4" }) }) }),
        /* @__PURE__ */ u(Yd, { children: t })
      ]
    }
  );
}
function ou({
  className: e,
  ...t
}) {
  return /* @__PURE__ */ u(
    Zd,
    {
      "data-slot": "select-scroll-up-button",
      className: oe(
        "flex cursor-default items-center justify-center py-1",
        e
      ),
      ...t,
      children: /* @__PURE__ */ u(Fs, { className: "size-4" })
    }
  );
}
function au({
  className: e,
  ...t
}) {
  return /* @__PURE__ */ u(
    Qd,
    {
      "data-slot": "select-scroll-down-button",
      className: oe(
        "flex cursor-default items-center justify-center py-1",
        e
      ),
      ...t,
      children: /* @__PURE__ */ u(mo, { className: "size-4" })
    }
  );
}
var Wn = "Switch", [iu] = Ve(Wn), [su, cu] = iu(Wn), ka = M(
  (e, t) => {
    const {
      __scopeSwitch: n,
      name: r,
      checked: o,
      defaultChecked: a,
      required: i,
      disabled: s,
      value: c = "on",
      onCheckedChange: l,
      form: f,
      ...p
    } = e, [h, m] = I(null), g = ee(t, (w) => m(w)), d = L(!1), v = h ? f || !!h.closest("form") : !0, [b = !1, y] = lt({
      prop: o,
      defaultProp: a,
      onChange: l
    });
    return /* @__PURE__ */ P(su, { scope: n, checked: b, disabled: s, children: [
      /* @__PURE__ */ u(
        X.button,
        {
          type: "button",
          role: "switch",
          "aria-checked": b,
          "aria-required": i,
          "data-state": Aa(b),
          "data-disabled": s ? "" : void 0,
          disabled: s,
          value: c,
          ...p,
          ref: g,
          onClick: K(e.onClick, (w) => {
            y((N) => !N), v && (d.current = w.isPropagationStopped(), d.current || w.stopPropagation());
          })
        }
      ),
      v && /* @__PURE__ */ u(
        lu,
        {
          control: h,
          bubbles: !d.current,
          name: r,
          value: c,
          checked: b,
          required: i,
          disabled: s,
          form: f,
          style: { transform: "translateX(-100%)" }
        }
      )
    ] });
  }
);
ka.displayName = Wn;
var Ea = "SwitchThumb", Pa = M(
  (e, t) => {
    const { __scopeSwitch: n, ...r } = e, o = cu(Ea, n);
    return /* @__PURE__ */ u(
      X.span,
      {
        "data-state": Aa(o.checked),
        "data-disabled": o.disabled ? "" : void 0,
        ...r,
        ref: t
      }
    );
  }
);
Pa.displayName = Ea;
var lu = (e) => {
  const { control: t, checked: n, bubbles: r = !0, ...o } = e, a = L(null), i = Rn(n), s = An(t);
  return H(() => {
    const c = a.current, l = window.HTMLInputElement.prototype, p = Object.getOwnPropertyDescriptor(l, "checked").set;
    if (i !== n && p) {
      const h = new Event("click", { bubbles: r });
      p.call(c, n), c.dispatchEvent(h);
    }
  }, [i, n, r]), /* @__PURE__ */ u(
    "input",
    {
      type: "checkbox",
      "aria-hidden": !0,
      defaultChecked: n,
      ...o,
      tabIndex: -1,
      ref: a,
      style: {
        ...e.style,
        ...s,
        position: "absolute",
        pointerEvents: "none",
        opacity: 0,
        margin: 0
      }
    }
  );
};
function Aa(e) {
  return e ? "checked" : "unchecked";
}
var du = ka, uu = Pa;
function fu({
  className: e,
  ...t
}) {
  return /* @__PURE__ */ u(
    du,
    {
      "data-slot": "switch",
      className: oe(
        "peer data-[state=checked]:bg-primary data-[state=unchecked]:bg-switch-background focus-visible:border-ring focus-visible:ring-ring/50 dark:data-[state=unchecked]:bg-input/80 inline-flex h-[1.15rem] w-8 shrink-0 items-center rounded-full border border-transparent transition-all outline-none focus-visible:ring-[3px] disabled:cursor-not-allowed disabled:opacity-50",
        e
      ),
      ...t,
      children: /* @__PURE__ */ u(
        uu,
        {
          "data-slot": "switch-thumb",
          className: oe(
            "bg-card dark:data-[state=unchecked]:bg-card-foreground dark:data-[state=checked]:bg-primary-foreground pointer-events-none block size-4 rounded-full ring-0 transition-transform data-[state=checked]:translate-x-[calc(100%-2px)] data-[state=unchecked]:translate-x-0"
          )
        }
      )
    }
  );
}
function pu() {
  const [e, t] = I(1), [n, r] = I({
    os: "",
    backupPath: "",
    projectPath: "\\\\10.1.8.200\\mes_data$\\NE11",
    username: "",
    password: "",
    backupFrequency: "daily",
    autoStart: !1
  }), [o, a] = I(""), [i, s] = I(""), [c, l] = I(0), [f, p] = I(0), h = 5, m = [
    { value: "win7", label: "Windows 7", icon: "🖥️" },
    { value: "win10", label: "Windows 10", icon: "💻" },
    { value: "win11", label: "Windows 11", icon: "🚀" },
    { value: "win-server-2019", label: "Windows Server 2019", icon: "🔷" }
  ], g = [
    { value: "D:\\数据保存路径", label: "D:\\数据保存路径", icon: "💾" },
    { value: "桌面数据存储路径", label: "桌面数据存储路径", icon: "📂" },
    { value: "custom", label: "自定义路径...", icon: "⚙️" }
  ], d = [
    { value: "hourly", label: "每小时", icon: "⚡" },
    { value: "daily", label: "每天", icon: "🌙" },
    { value: "weekly", label: "每周", icon: "📅" },
    { value: "monthly", label: "每月", icon: "📊" }
  ], v = () => {
    e < h && t(e + 1);
  }, b = () => {
    e > 1 && t(e - 1);
  }, y = () => {
    switch (e) {
      case 1:
        return n.os !== "";
      case 2:
        return n.backupPath !== "";
      case 3:
        return n.projectPath !== "";
      case 4:
        return n.username !== "" && n.password !== "";
      default:
        return !0;
    }
  }, w = (x) => {
    l(x.targetTouches[0].clientX);
  }, N = (x) => {
    p(x.targetTouches[0].clientX);
  }, k = () => {
    c - f > 75 && y() && e < h && v(), c - f < -75 && e > 1 && b();
  }, _ = (x) => {
    x.key === "ArrowRight" && y() && e < h && v(), x.key === "ArrowLeft" && e > 1 && b();
  }, E = () => {
    const x = `# 备份系统配置文件
# 生成时间: ${(/* @__PURE__ */ new Date()).toLocaleString("zh-CN")}

[系统信息]
操作系统=${n.os}

[备份设置]
本地备份路径=${n.backupPath}
项目文件夹路径=${n.projectPath}

[账号信息]
用户名=${n.username}
密码=${n.password}

[高级设置]
备份频率=${n.backupFrequency}
开机自启=${n.autoStart ? "是" : "否"}
`, D = new Blob([x], { type: "text/plain;charset=utf-8" }), W = URL.createObjectURL(D), z = document.createElement("a");
    z.href = W, z.download = "backup_config.ini", document.body.appendChild(z), z.click(), document.body.removeChild(z), URL.revokeObjectURL(W);
  };
  return /* @__PURE__ */ P(
    "div",
    {
      className: "min-h-screen bg-black relative overflow-hidden flex items-center justify-center p-4 touch-pan-y",
      onKeyDown: _,
      tabIndex: 0,
      children: [
        /* @__PURE__ */ u("div", { className: "absolute inset-0 bg-[radial-gradient(circle_at_center,_#1a1a2e_0%,_#000000_100%)]" }),
        /* @__PURE__ */ u("div", { className: "absolute inset-0 bg-[linear-gradient(rgba(0,255,255,0.03)_1px,transparent_1px),linear-gradient(90deg,rgba(0,255,255,0.03)_1px,transparent_1px)] bg-[size:50px_50px]" }),
        /* @__PURE__ */ u("div", { className: "absolute top-20 left-20 w-64 h-64 bg-cyan-500/20 rounded-full blur-3xl animate-pulse" }),
        /* @__PURE__ */ u("div", { className: "absolute bottom-20 right-20 w-96 h-96 bg-purple-500/20 rounded-full blur-3xl animate-pulse", style: { animationDelay: "1s" } }),
        /* @__PURE__ */ u("div", { className: "absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 w-[600px] h-[600px] bg-blue-500/10 rounded-full blur-3xl animate-pulse", style: { animationDelay: "2s" } }),
        /* @__PURE__ */ u("div", { className: "absolute inset-0 pointer-events-none bg-[linear-gradient(transparent_50%,rgba(0,255,255,0.02)_50%)] bg-[length:100%_4px]" }),
        /* @__PURE__ */ P(Fi, { className: "w-full max-w-4xl shadow-2xl relative z-10 bg-black/40 backdrop-blur-xl border-cyan-500/30", children: [
          /* @__PURE__ */ u("div", { className: "absolute -inset-0.5 bg-gradient-to-r from-cyan-500 via-purple-500 to-pink-500 rounded-lg blur opacity-20 group-hover:opacity-30 transition duration-1000" }),
          /* @__PURE__ */ P("div", { className: "relative", children: [
            /* @__PURE__ */ P(zi, { className: "border-b border-cyan-500/30", children: [
              /* @__PURE__ */ P("div", { className: "flex items-center gap-3", children: [
                /* @__PURE__ */ u("div", { className: "h-14 w-14 rounded-lg bg-gradient-to-br from-cyan-500 to-blue-600 flex items-center justify-center shadow-lg shadow-cyan-500/50", children: [
                  /* @__PURE__ */ u(Jn, { className: "h-6 w-6" }),
                  /* @__PURE__ */ u(Qn, { className: "h-6 w-6" }),
                  /* @__PURE__ */ u(Zn, { className: "h-6 w-6" }),
                  /* @__PURE__ */ u(er, { className: "h-6 w-6" }),
                  /* @__PURE__ */ u(tr, { className: "h-6 w-6" })
                ][e - 1] }),
                /* @__PURE__ */ P("div", { children: [
                  /* @__PURE__ */ u(Bi, { className: "text-3xl bg-gradient-to-r from-cyan-400 via-blue-400 to-purple-400 bg-clip-text text-transparent", children: "备份系统安装向导" }),
                  /* @__PURE__ */ u($i, { className: "text-cyan-300/70", children: "System Installation Protocol — Initializing..." })
                ] })
              ] }),
              /* @__PURE__ */ u("div", { className: "mt-6 flex justify-between items-center gap-2", children: [1, 2, 3, 4, 5].map((x) => /* @__PURE__ */ P("div", { className: "flex-1 flex items-center gap-2", children: [
                /* @__PURE__ */ P(
                  "button",
                  {
                    onClick: () => {
                      (x < e || x === e) && t(x);
                    },
                    disabled: x > e,
                    className: `relative h-12 w-12 rounded-full border-2 flex items-center justify-center transition-all duration-500 touch-manipulation focus:outline-none focus:ring-2 focus:ring-cyan-400 focus:ring-offset-2 focus:ring-offset-black ${x < e ? "border-cyan-400 bg-cyan-500/20 shadow-lg shadow-cyan-500/50 cursor-pointer hover:scale-105 active:scale-95" : x === e ? "border-cyan-400 bg-gradient-to-br from-cyan-500 to-blue-600 shadow-lg shadow-cyan-500/50 scale-110" : "border-gray-600 bg-gray-800/50 cursor-not-allowed"}`,
                    children: [
                      x < e ? /* @__PURE__ */ u(wt, { className: "h-5 w-5 text-cyan-300" }) : /* @__PURE__ */ u("span", { className: x === e ? "text-white font-semibold" : "text-gray-500", children: x }),
                      x === e && /* @__PURE__ */ u("div", { className: "absolute inset-0 rounded-full border-2 border-cyan-400 animate-ping opacity-75" })
                    ]
                  }
                ),
                x < 5 && /* @__PURE__ */ u(
                  "div",
                  {
                    className: `flex-1 h-1 rounded transition-all duration-500 ${x < e ? "bg-gradient-to-r from-cyan-500 to-blue-500 shadow-lg shadow-cyan-500/50" : "bg-gray-700"}`
                  }
                )
              ] }, x)) }),
              /* @__PURE__ */ P("div", { className: "mt-4 flex justify-between text-sm", children: [
                /* @__PURE__ */ P("span", { className: "text-cyan-400", children: [
                  "步骤 ",
                  e,
                  " / ",
                  h
                ] }),
                /* @__PURE__ */ P("span", { className: "text-purple-400", children: [
                  Math.round(e / h * 100),
                  "% 完成"
                ] })
              ] })
            ] }),
            /* @__PURE__ */ P(
              Wi,
              {
                className: "min-h-[450px] pt-8",
                onTouchStart: w,
                onTouchMove: N,
                onTouchEnd: k,
                children: [
                  e === 1 && /* @__PURE__ */ u("div", { className: "space-y-6 animate-in fade-in slide-in-from-right duration-500", children: /* @__PURE__ */ P("div", { children: [
                    /* @__PURE__ */ P("h3", { className: "text-xl mb-6 text-cyan-300 flex items-center gap-2", children: [
                      /* @__PURE__ */ u(Jn, { className: "h-6 w-6" }),
                      "第一步：选择操作系统"
                    ] }),
                    /* @__PURE__ */ u(
                      nr,
                      {
                        value: n.os,
                        onValueChange: (x) => r({ ...n, os: x }),
                        className: "grid grid-cols-1 md:grid-cols-2 gap-5",
                        children: m.map((x) => /* @__PURE__ */ P("div", { className: "relative group", children: [
                          /* @__PURE__ */ P(
                            "div",
                            {
                              className: `relative border-2 rounded-xl p-7 transition-all duration-300 cursor-pointer touch-manipulation active:scale-95 ${n.os === x.value ? "border-cyan-500 bg-gradient-to-br from-cyan-500/20 to-blue-500/20 shadow-lg shadow-cyan-500/50" : "border-gray-700 bg-gray-900/50 hover:border-cyan-500/50 hover:bg-gray-800/50"}`,
                              children: [
                                /* @__PURE__ */ P("div", { className: "flex items-center space-x-4", children: [
                                  /* @__PURE__ */ u(rr, { value: x.value, id: x.value, className: "border-cyan-500 h-6 w-6" }),
                                  /* @__PURE__ */ P(Be, { htmlFor: x.value, className: "flex-1 cursor-pointer flex items-center gap-3 text-lg", children: [
                                    /* @__PURE__ */ u("span", { className: "text-4xl", children: x.icon }),
                                    /* @__PURE__ */ u("span", { className: "text-cyan-100", children: x.label })
                                  ] })
                                ] }),
                                n.os === x.value && /* @__PURE__ */ u("div", { className: "absolute top-3 right-3", children: /* @__PURE__ */ u(wt, { className: "h-6 w-6 text-cyan-400" }) })
                              ]
                            }
                          ),
                          n.os === x.value && /* @__PURE__ */ u("div", { className: "absolute -inset-0.5 bg-gradient-to-r from-cyan-500 to-blue-500 rounded-xl blur opacity-30 -z-10" })
                        ] }, x.value))
                      }
                    )
                  ] }) }),
                  e === 2 && /* @__PURE__ */ u("div", { className: "space-y-6 animate-in fade-in slide-in-from-right duration-500", children: /* @__PURE__ */ P("div", { children: [
                    /* @__PURE__ */ P("h3", { className: "text-xl mb-6 text-cyan-300 flex items-center gap-2", children: [
                      /* @__PURE__ */ u(Qn, { className: "h-6 w-6" }),
                      "第二步：选择本地备份路径"
                    ] }),
                    /* @__PURE__ */ u(
                      nr,
                      {
                        value: o,
                        onValueChange: (x) => {
                          a(x), x !== "custom" && r({ ...n, backupPath: x });
                        },
                        className: "space-y-5",
                        children: g.map((x) => /* @__PURE__ */ P("div", { className: "space-y-3", children: [
                          /* @__PURE__ */ P("div", { className: "relative group", children: [
                            /* @__PURE__ */ P(
                              "div",
                              {
                                className: `relative border-2 rounded-xl p-6 transition-all duration-300 cursor-pointer touch-manipulation active:scale-95 ${o === x.value ? "border-cyan-500 bg-gradient-to-br from-cyan-500/20 to-blue-500/20 shadow-lg shadow-cyan-500/50" : "border-gray-700 bg-gray-900/50 hover:border-cyan-500/50 hover:bg-gray-800/50"}`,
                                children: [
                                  /* @__PURE__ */ P("div", { className: "flex items-center space-x-4", children: [
                                    /* @__PURE__ */ u(rr, { value: x.value, id: x.value, className: "border-cyan-500 h-6 w-6" }),
                                    /* @__PURE__ */ P(Be, { htmlFor: x.value, className: "flex-1 cursor-pointer flex items-center gap-3 text-lg", children: [
                                      /* @__PURE__ */ u("span", { className: "text-3xl", children: x.icon }),
                                      /* @__PURE__ */ u("span", { className: "text-cyan-100", children: x.label })
                                    ] })
                                  ] }),
                                  o === x.value && /* @__PURE__ */ u("div", { className: "absolute top-4 right-4", children: /* @__PURE__ */ u(wt, { className: "h-6 w-6 text-cyan-400" }) })
                                ]
                              }
                            ),
                            o === x.value && /* @__PURE__ */ u("div", { className: "absolute -inset-0.5 bg-gradient-to-r from-cyan-500 to-blue-500 rounded-xl blur opacity-30 -z-10" })
                          ] }),
                          x.value === "custom" && o === "custom" && /* @__PURE__ */ u("div", { className: "ml-12 animate-in slide-in-from-top duration-300", children: /* @__PURE__ */ u(
                            xt,
                            {
                              placeholder: "请输入自定义路径，例如: E:\\备份数据",
                              value: i,
                              onChange: (D) => {
                                s(D.target.value), r({ ...n, backupPath: D.target.value });
                              },
                              className: "bg-gray-900/50 border-cyan-500/50 text-cyan-100 placeholder:text-gray-500 focus:border-cyan-400 focus:ring-cyan-400/50 h-14 text-lg"
                            }
                          ) })
                        ] }, x.value))
                      }
                    )
                  ] }) }),
                  e === 3 && /* @__PURE__ */ u("div", { className: "space-y-6 animate-in fade-in slide-in-from-right duration-500", children: /* @__PURE__ */ P("div", { children: [
                    /* @__PURE__ */ P("h3", { className: "text-xl mb-6 text-cyan-300 flex items-center gap-2", children: [
                      /* @__PURE__ */ u(Zn, { className: "h-6 w-6" }),
                      "第三步：选择项目文件夹保存路径"
                    ] }),
                    /* @__PURE__ */ P("div", { className: "space-y-4", children: [
                      /* @__PURE__ */ P("div", { className: "relative border-2 border-cyan-500/50 rounded-xl p-8 bg-gradient-to-br from-cyan-500/10 to-blue-500/10 shadow-lg shadow-cyan-500/30", children: [
                        /* @__PURE__ */ u("div", { className: "absolute -inset-0.5 bg-gradient-to-r from-cyan-500 to-blue-500 rounded-xl blur opacity-20 -z-10" }),
                        /* @__PURE__ */ P("div", { className: "flex items-start space-x-4", children: [
                          /* @__PURE__ */ u("div", { className: "p-3 rounded-lg bg-cyan-500/20", children: /* @__PURE__ */ u(wt, { className: "h-7 w-7 text-cyan-400" }) }),
                          /* @__PURE__ */ P("div", { className: "flex-1", children: [
                            /* @__PURE__ */ u(Be, { className: "text-base mb-4 block text-cyan-300", children: "已设置项目路径（NE11）" }),
                            /* @__PURE__ */ u(
                              xt,
                              {
                                value: n.projectPath,
                                onChange: (x) => r({ ...n, projectPath: x.target.value }),
                                className: "bg-gray-900/70 border-cyan-500/50 text-cyan-100 font-mono focus:border-cyan-400 focus:ring-cyan-400/50 h-14 text-base"
                              }
                            ),
                            /* @__PURE__ */ u("p", { className: "text-sm text-gray-400 mt-4 font-mono", children: "→ 默认路径: \\\\10.1.8.200\\mes_data$\\NE11" })
                          ] })
                        ] })
                      ] }),
                      /* @__PURE__ */ P("div", { className: "flex items-start gap-3 bg-blue-500/10 border border-blue-500/30 p-5 rounded-xl", children: [
                        /* @__PURE__ */ u("div", { className: "text-3xl", children: "💡" }),
                        /* @__PURE__ */ u("p", { className: "text-base text-blue-300", children: "提示：您可以修改此路径或保持默认值" })
                      ] })
                    ] })
                  ] }) }),
                  e === 4 && /* @__PURE__ */ u("div", { className: "space-y-6 animate-in fade-in slide-in-from-right duration-500", children: /* @__PURE__ */ P("div", { children: [
                    /* @__PURE__ */ P("h3", { className: "text-xl mb-6 text-cyan-300 flex items-center gap-2", children: [
                      /* @__PURE__ */ u(er, { className: "h-6 w-6" }),
                      "第四步：配置账号和备份选项"
                    ] }),
                    /* @__PURE__ */ P("div", { className: "space-y-6", children: [
                      /* @__PURE__ */ P("div", { className: "space-y-3", children: [
                        /* @__PURE__ */ u(Be, { htmlFor: "username", className: "text-cyan-300 text-base", children: "用户名" }),
                        /* @__PURE__ */ u(
                          xt,
                          {
                            id: "username",
                            placeholder: "请输入用户名",
                            value: n.username,
                            onChange: (x) => r({ ...n, username: x.target.value }),
                            className: "bg-gray-900/50 border-cyan-500/50 text-cyan-100 placeholder:text-gray-500 focus:border-cyan-400 focus:ring-cyan-400/50 h-14 text-lg"
                          }
                        )
                      ] }),
                      /* @__PURE__ */ P("div", { className: "space-y-3", children: [
                        /* @__PURE__ */ u(Be, { htmlFor: "password", className: "text-cyan-300 text-base", children: "密码" }),
                        /* @__PURE__ */ u(
                          xt,
                          {
                            id: "password",
                            type: "password",
                            placeholder: "请输入密码",
                            value: n.password,
                            onChange: (x) => r({ ...n, password: x.target.value }),
                            className: "bg-gray-900/50 border-cyan-500/50 text-cyan-100 placeholder:text-gray-500 focus:border-cyan-400 focus:ring-cyan-400/50 h-14 text-lg"
                          }
                        )
                      ] }),
                      /* @__PURE__ */ P("div", { className: "space-y-3", children: [
                        /* @__PURE__ */ u(Be, { htmlFor: "frequency", className: "text-cyan-300 text-base", children: "备份频率" }),
                        /* @__PURE__ */ P(
                          Jd,
                          {
                            value: n.backupFrequency,
                            onValueChange: (x) => r({ ...n, backupFrequency: x }),
                            children: [
                              /* @__PURE__ */ u(tu, { id: "frequency", className: "bg-gray-900/50 border-cyan-500/50 text-cyan-100 focus:border-cyan-400 focus:ring-cyan-400/50 h-14 text-lg", children: /* @__PURE__ */ u(eu, {}) }),
                              /* @__PURE__ */ u(nu, { className: "bg-gray-900 border-cyan-500/50", children: d.map((x) => /* @__PURE__ */ u(ru, { value: x.value, className: "text-cyan-100 focus:bg-cyan-500/20 focus:text-cyan-100 h-12 text-base", children: /* @__PURE__ */ P("span", { className: "flex items-center gap-2", children: [
                                /* @__PURE__ */ u("span", { className: "text-xl", children: x.icon }),
                                /* @__PURE__ */ u("span", { children: x.label })
                              ] }) }, x.value)) })
                            ]
                          }
                        )
                      ] }),
                      /* @__PURE__ */ P("div", { className: "relative border-2 border-purple-500/50 rounded-xl p-6 bg-gradient-to-br from-purple-500/10 to-pink-500/10 shadow-lg shadow-purple-500/30 touch-manipulation", children: [
                        /* @__PURE__ */ u("div", { className: "absolute -inset-0.5 bg-gradient-to-r from-purple-500 to-pink-500 rounded-xl blur opacity-20 -z-10" }),
                        /* @__PURE__ */ P("div", { className: "flex items-center justify-between gap-4", children: [
                          /* @__PURE__ */ P("div", { className: "space-y-2 flex-1", children: [
                            /* @__PURE__ */ u(Be, { htmlFor: "autostart", className: "text-cyan-300 text-base cursor-pointer", children: "开机自启动" }),
                            /* @__PURE__ */ u("p", { className: "text-sm text-gray-400", children: "系统启动时自动运行备份程序" })
                          ] }),
                          /* @__PURE__ */ u(
                            fu,
                            {
                              id: "autostart",
                              checked: n.autoStart,
                              onCheckedChange: (x) => r({ ...n, autoStart: x }),
                              className: "data-[state=checked]:bg-gradient-to-r data-[state=checked]:from-cyan-500 data-[state=checked]:to-blue-500 scale-125"
                            }
                          )
                        ] })
                      ] })
                    ] })
                  ] }) }),
                  e === 5 && /* @__PURE__ */ P("div", { className: "space-y-6 animate-in fade-in slide-in-from-right duration-500", children: [
                    /* @__PURE__ */ P("div", { className: "text-center", children: [
                      /* @__PURE__ */ P("div", { className: "relative inline-flex items-center justify-center w-28 h-28 rounded-full bg-gradient-to-br from-cyan-500 to-blue-600 mb-6 shadow-2xl shadow-cyan-500/50", children: [
                        /* @__PURE__ */ u("div", { className: "absolute inset-0 rounded-full border-4 border-cyan-400 animate-ping opacity-75" }),
                        /* @__PURE__ */ u(tr, { className: "h-14 w-14 text-white relative z-10" })
                      ] }),
                      /* @__PURE__ */ u("h3", { className: "text-2xl mb-2 bg-gradient-to-r from-cyan-400 to-purple-400 bg-clip-text text-transparent", children: "配置完成" }),
                      /* @__PURE__ */ u("p", { className: "text-gray-400 mb-8 text-base", children: "System configuration ready for deployment" })
                    ] }),
                    /* @__PURE__ */ P("div", { className: "space-y-3 bg-gradient-to-br from-gray-900/70 to-gray-800/70 p-6 rounded-xl border border-cyan-500/30 text-sm backdrop-blur", children: [
                      /* @__PURE__ */ P("div", { className: "flex justify-between py-3 border-b border-cyan-500/20", children: [
                        /* @__PURE__ */ u("span", { className: "text-gray-400", children: "操作系统:" }),
                        /* @__PURE__ */ u("span", { className: "text-cyan-300", children: m.find((x) => x.value === n.os)?.label })
                      ] }),
                      /* @__PURE__ */ P("div", { className: "flex justify-between py-3 border-b border-cyan-500/20", children: [
                        /* @__PURE__ */ u("span", { className: "text-gray-400", children: "本地备份路径:" }),
                        /* @__PURE__ */ u("span", { className: "text-cyan-300 text-right max-w-xs truncate font-mono text-xs", children: n.backupPath })
                      ] }),
                      /* @__PURE__ */ P("div", { className: "flex justify-between py-3 border-b border-cyan-500/20", children: [
                        /* @__PURE__ */ u("span", { className: "text-gray-400", children: "项目路径:" }),
                        /* @__PURE__ */ u("span", { className: "text-cyan-300 text-right max-w-xs truncate font-mono text-xs", children: n.projectPath })
                      ] }),
                      /* @__PURE__ */ P("div", { className: "flex justify-between py-3 border-b border-cyan-500/20", children: [
                        /* @__PURE__ */ u("span", { className: "text-gray-400", children: "用户名:" }),
                        /* @__PURE__ */ u("span", { className: "text-cyan-300", children: n.username })
                      ] }),
                      /* @__PURE__ */ P("div", { className: "flex justify-between py-3 border-b border-cyan-500/20", children: [
                        /* @__PURE__ */ u("span", { className: "text-gray-400", children: "备份频率:" }),
                        /* @__PURE__ */ u("span", { className: "text-cyan-300", children: d.find((x) => x.value === n.backupFrequency)?.label })
                      ] }),
                      /* @__PURE__ */ P("div", { className: "flex justify-between py-3", children: [
                        /* @__PURE__ */ u("span", { className: "text-gray-400", children: "开机自启:" }),
                        /* @__PURE__ */ u("span", { className: n.autoStart ? "text-green-400" : "text-gray-500", children: n.autoStart ? "✓ 已启用" : "✗ 未启用" })
                      ] })
                    ] }),
                    /* @__PURE__ */ P(
                      bt,
                      {
                        className: "w-full relative group overflow-hidden bg-gradient-to-r from-cyan-500 to-blue-600 hover:from-cyan-400 hover:to-blue-500 shadow-lg shadow-cyan-500/50 transition-all duration-300 h-16 text-lg touch-manipulation active:scale-95",
                        size: "lg",
                        onClick: E,
                        children: [
                          /* @__PURE__ */ u("div", { className: "absolute inset-0 bg-gradient-to-r from-transparent via-white/20 to-transparent translate-x-[-200%] group-hover:translate-x-[200%] transition-transform duration-1000" }),
                          /* @__PURE__ */ u(Vs, { className: "mr-2 h-6 w-6" }),
                          "生成配置并下载到本地"
                        ]
                      }
                    ),
                    /* @__PURE__ */ P("p", { className: "text-sm text-center text-gray-500 flex items-center justify-center gap-2", children: [
                      /* @__PURE__ */ u("span", { className: "inline-block w-2 h-2 bg-cyan-400 rounded-full animate-pulse" }),
                      "下载后请运行配置文件以完成安装"
                    ] })
                  ] }),
                  /* @__PURE__ */ P("div", { className: "flex justify-between mt-8 pt-6 border-t border-cyan-500/20 gap-4", children: [
                    /* @__PURE__ */ P(
                      bt,
                      {
                        variant: "outline",
                        onClick: b,
                        disabled: e === 1,
                        className: "border-cyan-500/50 text-cyan-300 hover:bg-cyan-500/20 hover:text-cyan-100 disabled:opacity-30 disabled:cursor-not-allowed transition-all duration-300 h-14 px-8 text-base touch-manipulation active:scale-95 focus:ring-2 focus:ring-cyan-400 focus:ring-offset-2 focus:ring-offset-black",
                        children: [
                          /* @__PURE__ */ u(Is, { className: "mr-2 h-5 w-5" }),
                          "上一步"
                        ]
                      }
                    ),
                    e < h ? /* @__PURE__ */ P(
                      bt,
                      {
                        onClick: v,
                        disabled: !y(),
                        className: "bg-gradient-to-r from-cyan-500 to-blue-600 hover:from-cyan-400 hover:to-blue-500 disabled:opacity-30 disabled:cursor-not-allowed shadow-lg shadow-cyan-500/50 transition-all duration-300 h-14 px-8 text-base touch-manipulation active:scale-95 focus:ring-2 focus:ring-cyan-400 focus:ring-offset-2 focus:ring-offset-black",
                        children: [
                          "下一步",
                          /* @__PURE__ */ u(Ls, { className: "ml-2 h-5 w-5" })
                        ]
                      }
                    ) : /* @__PURE__ */ u(
                      bt,
                      {
                        variant: "outline",
                        onClick: () => {
                          t(1), r({
                            os: "",
                            backupPath: "",
                            projectPath: "\\\\10.1.8.200\\mes_data$\\NE11",
                            username: "",
                            password: "",
                            backupFrequency: "daily",
                            autoStart: !1
                          }), a(""), s("");
                        },
                        className: "border-purple-500/50 text-purple-300 hover:bg-purple-500/20 hover:text-purple-100 transition-all duration-300 h-14 px-8 text-base touch-manipulation active:scale-95 focus:ring-2 focus:ring-purple-400 focus:ring-offset-2 focus:ring-offset-black",
                        children: "重新配置"
                      }
                    )
                  ] }),
                  /* @__PURE__ */ u("div", { className: "mt-6 text-center text-xs text-gray-500", children: "💡 提示：支持左右滑动切换步骤 | 键盘方向键导航" })
                ]
              }
            )
          ] })
        ] })
      ]
    }
  );
}
function mu() {
  return /* @__PURE__ */ u(pu, {});
}
const hu = /* @__PURE__ */ Object.freeze(/* @__PURE__ */ Object.defineProperty({
  __proto__: null,
  default: mu
}, Symbol.toStringTag, { value: "Module" }));
export {
  gu as Code0_8
};
