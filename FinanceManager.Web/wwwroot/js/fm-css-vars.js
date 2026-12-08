// Central, whitelisted CSSOM bridge for continuous dynamic values (Issue #672).
// This is the ONLY productive JavaScript file allowed to write CSS custom properties
// generically (besides the single hashed loading-bar color line in financeManager.js).
// The bridge never writes CSS declaration strings, selectors, cssText or style
// attributes; it exclusively sets/removes registered --fm-* custom properties on
// elements carrying the matching data-fm-* attribute.
//
// Usage from Blazor: window.fmCssVars.apply(rootElement) after rendering;
// window.fmCssVars.clear(rootElement) on disposal. Both operations are idempotent.
(function () {
  "use strict";

  // Marker attribute the bridge sets on every managed element. It makes stale
  // elements findable after Blazor diffing removed a data-fm-* attribute, so the
  // orphaned custom property can be cleaned up instead of leaking stale values.
  var MANAGED_MARKER = "data-fm-css-vars-managed";

  // Numeric ranges are inclusive. Out-of-range finite numbers are clamped;
  // NaN, Infinity and non-numeric input are rejected (property removed).
  var KINDS = {
    percent: { min: 0, max: 100, unit: "" },
    px1000: { min: 0, max: 1000, unit: "" }
  };

  // Explicitly registered color tokens. Anything not in this map and not a
  // strict hex color is rejected; url(), expression(), rgb(), hsl() or any
  // other CSS function syntax is never accepted.
  var COLOR_TOKENS = {
    "chart-1": "var(--chart-1)",
    "chart-2": "var(--chart-2)",
    "chart-3": "var(--chart-3)",
    "chart-4": "var(--chart-4)",
    "chart-5": "var(--chart-5)",
    "chart-6": "var(--chart-6)",
    "chart-7": "var(--chart-7)",
    "chart-8": "var(--chart-8)",
    "chart-muted": "var(--chart-muted, var(--muted))"
  };

  var HEX_COLOR = /^#(?:[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$/;

  function validateNumber(raw, kind) {
    if (typeof raw !== "string" || raw.trim() === "") {
      return null;
    }
    // Invariant culture: plain JSON-style decimal number, no grouping, no units,
    // no scientific notation tricks beyond what parseFloat accepts - the regex
    // pins the exact accepted shape so "12abc" or "1,5" never slip through.
    if (!/^-?\d+(?:\.\d+)?$/.test(raw.trim())) {
      return null;
    }
    var value = parseFloat(raw.trim());
    if (!isFinite(value)) {
      return null;
    }
    var range = KINDS[kind];
    if (value < range.min) { value = range.min; }
    if (value > range.max) { value = range.max; }
    return String(value);
  }

  function validateColor(raw, allowTokens) {
    if (typeof raw !== "string") {
      return null;
    }
    var value = raw.trim();
    if (HEX_COLOR.test(value)) {
      return value.toLowerCase();
    }
    if (allowTokens && Object.prototype.hasOwnProperty.call(COLOR_TOKENS, value)) {
      return COLOR_TOKENS[value];
    }
    return null;
  }

  // Registry: data attribute -> custom property + validation kind.
  // Exactly one custom property per data attribute; extensions require unit
  // tests and a documented rationale (see plan section 5.2).
  var REGISTRY = {
    "data-fm-width-percent": { prop: "--fm-width-percent", validate: function (v) { return validateNumber(v, "percent"); } },
    "data-fm-left-percent": { prop: "--fm-left-percent", validate: function (v) { return validateNumber(v, "percent"); } },
    "data-fm-height-percent": { prop: "--fm-height-percent", validate: function (v) { return validateNumber(v, "percent"); } },
    "data-fm-height-px": { prop: "--fm-height-px", validate: function (v) { return validateNumber(v, "px1000"); } },
    "data-fm-progress-percent": { prop: "--fm-progress-percent", validate: function (v) { return validateNumber(v, "percent"); } },
    "data-fm-color": { prop: "--fm-color", validate: function (v) { return validateColor(v, false); } },
    "data-fm-bar-color": { prop: "--fm-bar-color", validate: function (v) { return validateColor(v, true); } },
    "data-fm-positive-color": { prop: "--fm-positive-color", validate: function (v) { return validateColor(v, true); } },
    "data-fm-negative-color": { prop: "--fm-negative-color", validate: function (v) { return validateColor(v, true); } }
  };

  var ATTRIBUTES = Object.keys(REGISTRY);
  var UNION_SELECTOR = ATTRIBUTES.map(function (a) { return "[" + a + "]"; }).join(",") + ",[" + MANAGED_MARKER + "]";

  function collectCandidates(root) {
    var elements = [];
    if (!root || root.nodeType !== 1) {
      return elements;
    }
    if (root.matches && root.matches(UNION_SELECTOR)) {
      elements.push(root);
    }
    if (root.querySelectorAll) {
      var found = root.querySelectorAll(UNION_SELECTOR);
      for (var i = 0; i < found.length; i++) {
        elements.push(found[i]);
      }
    }
    return elements;
  }

  function applyElement(el) {
    var managed = false;
    for (var i = 0; i < ATTRIBUTES.length; i++) {
      var attr = ATTRIBUTES[i];
      var entry = REGISTRY[attr];
      var validated = null;
      if (el.hasAttribute(attr)) {
        validated = entry.validate(el.getAttribute(attr));
      }
      if (validated !== null) {
        el.style.setProperty(entry.prop, validated);
        managed = true;
      } else {
        // Missing or invalid attribute: remove the property so no stale value
        // survives Blazor diffing.
        el.style.removeProperty(entry.prop);
      }
    }
    if (managed) {
      el.setAttribute(MANAGED_MARKER, "");
    } else {
      el.removeAttribute(MANAGED_MARKER);
    }
  }

  function clearElement(el) {
    for (var i = 0; i < ATTRIBUTES.length; i++) {
      el.style.removeProperty(REGISTRY[ATTRIBUTES[i]].prop);
    }
    el.removeAttribute(MANAGED_MARKER);
  }

  var api = {
    apply: function (root) {
      collectCandidates(root).forEach(applyElement);
    },
    clear: function (root) {
      collectCandidates(root).forEach(clearElement);
    },
    // Exposed for tests and for the static guard registry; not part of the
    // productive component contract.
    registeredAttributes: ATTRIBUTES.slice()
  };

  if (typeof window !== "undefined") {
    window.fmCssVars = api;
  }

  // Node/CommonJS export for the dependency-free validation unit tests; the
  // productive browser path only uses window.fmCssVars.
  if (typeof module !== "undefined" && module.exports) {
    module.exports = {
      api: api,
      internals: {
        validateNumber: validateNumber,
        validateColor: validateColor,
        REGISTRY: REGISTRY,
        COLOR_TOKENS: COLOR_TOKENS,
        MANAGED_MARKER: MANAGED_MARKER
      }
    };
  }
})();
