// CSP-compatible wiring for the server-rendered Blazor reconnect UI (Issue #672, Paket 10).
// The framework (UserSpecifiedDisplay) toggles exactly one components-reconnect-* state class
// on #components-reconnect-modal and dispatches "components-reconnect-state-changed" on that
// element. This script translates the state into visibility of the inner state blocks
// (reconnect-state-active class), moves focus to the primary action, and wires the
// Retry/Resume/Reload buttons exclusively through addEventListener - no inline handlers,
// no inline scripts, no dynamic <style> elements, no style attributes.
//
// Idempotence: the script may execute more than once and enhanced navigation may replace the
// modal element. A window-level guard prevents duplicate script-level observers, a DOM marker
// keeps each individual modal single-attached, and a MutationObserver wires a replacement modal.
(function () {
  "use strict";

  var MODAL_ID = "components-reconnect-modal";
  var STATE_CLASS_PREFIX = "components-reconnect-";
  var ACTIVE_CLASS = "reconnect-state-active";
  var GUARD = "__fmReconnectModalWired";
  // Priority order for defective multi-class states: transient retry feedback wins over the
  // generic show class; terminal/blocking states win over both. The framework normally toggles
  // exactly one state class, but this fallback must never strand a retrying circuit as "show".
  var STATES = ["retrying", "failed", "paused", "resume-failed", "rejected", "show", "hide"];

  function stateFromClasses(classList) {
    for (var i = 0; i < STATES.length; i++) {
      if (classList.contains(STATE_CLASS_PREFIX + STATES[i])) {
        return STATES[i];
      }
    }
    return "hide";
  }

  function matchesState(blockStateAttr, state) {
    if (!blockStateAttr) {
      return false;
    }
    var tokens = blockStateAttr.split(/\s+/);
    for (var i = 0; i < tokens.length; i++) {
      if (tokens[i] === state) {
        return true;
      }
    }
    return false;
  }

  function applyState(modal, state) {
    var blocks = modal.querySelectorAll("[data-reconnect-state]");
    var activeBlock = null;
    for (var i = 0; i < blocks.length; i++) {
      var matches = state !== "hide" && matchesState(blocks[i].getAttribute("data-reconnect-state"), state);
      blocks[i].classList.toggle(ACTIVE_CLASS, matches);
      if (matches && !activeBlock) {
        activeBlock = blocks[i];
      }
    }
    return activeBlock;
  }

  function focusPrimaryAction(block) {
    if (!block) {
      return;
    }
    var primary = block.querySelector("[data-reconnect-action]");
    if (primary && typeof primary.focus === "function") {
      try {
        primary.focus({ preventScroll: true });
      } catch (e) {
        // Focus is a convenience; never let it break state handling.
      }
    }
  }

  // Blocking states present a centered modal dialog with backdrop: keyboard and screenreader
  // users must not reach the dead application behind it. The application shell is therefore
  // made inert while a blocking state is active; the modal itself lives outside the shell.
  var BLOCKING_STATES = ["failed", "paused", "resume-failed", "rejected"];
  var APP_SHELL_SELECTOR = ".app-shell";
  var MAIN_CONTENT_SELECTOR = "main.content, main";

  function isBlockingState(state) {
    return BLOCKING_STATES.indexOf(state) !== -1;
  }

  function setAppInert(doc, inertOn) {
    if (!doc || typeof doc.querySelector !== "function") {
      return;
    }
    var shell = doc.querySelector(APP_SHELL_SELECTOR);
    if (!shell) {
      return;
    }
    if (inertOn) {
      shell.setAttribute("inert", "");
    } else {
      shell.removeAttribute("inert");
    }
  }

  function isInDocument(doc, element) {
    try {
      return !doc || typeof doc.contains !== "function" || doc.contains(element);
    } catch (e) {
      return false;
    }
  }

  // Returns focus after a blocking episode: back to the element that was focused before the
  // dialog appeared, falling back to the main content area. Never steals focus when the user
  // already moved outside the modal.
  function restoreFocus(doc, modal, savedFocus) {
    try {
      var active = doc.activeElement;
      if (active && !(modal === active || (typeof modal.contains === "function" && modal.contains(active)))) {
        return;
      }
      if (savedFocus && typeof savedFocus.focus === "function" && isInDocument(doc, savedFocus)) {
        savedFocus.focus({ preventScroll: true });
        return;
      }
      if (typeof doc.querySelector === "function") {
        var main = doc.querySelector(MAIN_CONTENT_SELECTOR);
        if (main && typeof main.focus === "function") {
          if (typeof main.hasAttribute === "function" && !main.hasAttribute("tabindex")) {
            main.setAttribute("tabindex", "-1");
          }
          main.focus({ preventScroll: true });
        }
      }
    } catch (e) {
      // Focus restoration is a convenience; never let it break state handling.
    }
  }

  function wire(modal, doc) {
    if (!modal || modal.getAttribute("data-fm-reconnect-wired") === "true") {
      return false;
    }
    modal.setAttribute("data-fm-reconnect-wired", "true");

    var lastFocusedState = null;
    var savedFocus = null;
    var inertApplied = false;

    function handleStateChanged(event) {
      var state = event && event.detail && event.detail.state
        ? event.detail.state
        : stateFromClasses(modal.classList);
      var activeBlock = applyState(modal, state);

      if (isBlockingState(state)) {
        // Remember the pre-dialog focus once per blocking episode before moving it into the
        // dialog, so it can be restored when the modal hides again.
        if (!savedFocus && doc && doc.activeElement && doc.activeElement !== doc.body
          && !(typeof modal.contains === "function" && modal.contains(doc.activeElement))) {
          savedFocus = doc.activeElement;
        }
        if (!inertApplied) {
          setAppInert(doc, true);
          inertApplied = true;
        }
        // Focus the primary action only when the state actually changes: the framework
        // re-dispatches the event every second while retrying (countdown), and re-focusing
        // each time would steal focus from the user's current interaction.
        if (state !== lastFocusedState) {
          lastFocusedState = state;
          focusPrimaryAction(activeBlock);
        }
      } else {
        lastFocusedState = null;
        if (inertApplied) {
          setAppInert(doc, false);
          inertApplied = false;
        }
        // Non-blocking states (show/retrying) never receive focus. On hide the focus returns
        // to the previously active element, but only if it is still inside the modal.
        if (state === "hide") {
          restoreFocus(doc, modal, savedFocus);
          savedFocus = null;
        }
      }

      if (state === "failed") {
        doc.addEventListener("visibilitychange", retryWhenVisible);
      } else {
        doc.removeEventListener("visibilitychange", retryWhenVisible);
      }
    }

    modal.addEventListener("components-reconnect-state-changed", handleStateChanged);

    modal.addEventListener("click", function (event) {
      var target = event.target;
      if (!target || typeof target.closest !== "function") {
        return;
      }
      var actionElement = target.closest("[data-reconnect-action]");
      if (!actionElement || !modal.contains(actionElement)) {
        return;
      }
      var action = actionElement.getAttribute("data-reconnect-action");
      if (action === "retry") {
        retry();
      } else if (action === "resume") {
        resume();
      } else if (action === "reload") {
        reloadPage();
      }
    });

    // Synchronize inner blocks with whatever state the framework already set before
    // this script executed (script order vs. framework start is not guaranteed). Running
    // the handler once also applies inert/focus if the framework already reached a
    // blocking state; in the hidden base state this is a no-op.
    handleStateChanged(null);
    return true;
  }

  // Manual retry/resume actions must never overlap each other or the framework's own
  // reconnect loop. The framework's reconnect implementation is not concurrency-safe;
  // a second click therefore joins the already running operation instead of starting
  // another CircuitManager attempt. While the framework still reports show/retrying,
  // manual intervention is inhibited completely (those states offer no manual buttons).
  var manualReconnectOperation = null;

  function runManualOperation(operation) {
    if (manualReconnectOperation) {
      return manualReconnectOperation;
    }

    manualReconnectOperation = Promise.resolve()
      .then(operation)
      .then(function (result) {
        manualReconnectOperation = null;
        return result;
      }, function (error) {
        manualReconnectOperation = null;
        throw error;
      });
    return manualReconnectOperation;
  }

  function automaticReconnectActive() {
    try {
      var activeModal = doc_default().getElementById(MODAL_ID);
      if (!activeModal || !activeModal.classList) {
        return false;
      }
      var resolvedState = stateFromClasses(activeModal.classList);
      return resolvedState === "show" || resolvedState === "retrying";
    } catch (e) {
      return false;
    }
  }

  function retry() {
    if (automaticReconnectActive()) {
      return Promise.resolve(false);
    }

    return runManualOperation(function () {
      doc_default().removeEventListener("visibilitychange", retryWhenVisible);
      var blazor = typeof window !== "undefined" ? window.Blazor : null;
      if (!blazor || typeof blazor.reconnect !== "function") {
        reloadPage();
        return false;
      }
      return Promise.resolve()
        .then(function () { return blazor.reconnect(); })
        .then(function (successful) {
          if (!successful) {
            // Server reachable, but the circuit is gone: try resume, then fall back to reload.
            var resumeFn = typeof blazor.resumeCircuit === "function" ? blazor.resumeCircuit : null;
            if (!resumeFn) {
              reloadPage();
              return;
            }
            return blazor.resumeCircuit().then(function (resumed) {
              if (!resumed) {
                reloadPage();
              }
            }, function () {
              reloadPage();
            });
          }
        })
        .catch(function () {
          // Server currently unreachable: retry automatically when the tab becomes visible again.
          doc_default().addEventListener("visibilitychange", retryWhenVisible);
        });
    });
  }

  function resume() {
    if (automaticReconnectActive()) {
      return Promise.resolve(false);
    }

    return runManualOperation(function () {
      var blazor = typeof window !== "undefined" ? window.Blazor : null;
      if (!blazor || typeof blazor.resumeCircuit !== "function") {
        reloadPage();
        return false;
      }
      return Promise.resolve()
        .then(function () { return blazor.resumeCircuit(); })
        .then(function (successful) {
          if (!successful) {
            reloadPage();
          }
        })
        .catch(function () {
          var modal = doc_default().getElementById(MODAL_ID);
          if (modal && modal.classList.contains(STATE_CLASS_PREFIX + "paused")) {
            modal.classList.replace(STATE_CLASS_PREFIX + "paused", STATE_CLASS_PREFIX + "resume-failed");
            applyState(modal, "resume-failed");
          }
        });
    });
  }

  function reloadPage() {
    if (typeof window !== "undefined" && window.location) {
      window.location.reload();
    }
  }

  function retryWhenVisible() {
    if (doc_default().visibilityState === "visible") {
      retry();
    }
  }

  function doc_default() {
    return typeof document !== "undefined" ? document : { addEventListener: function () { }, removeEventListener: function () { }, getElementById: function () { return null; }, visibilityState: "visible" };
  }

  if (typeof window !== "undefined" && typeof document !== "undefined") {
    if (!window[GUARD]) {
      window[GUARD] = true;
      var attach = function () {
        wire(document.getElementById(MODAL_ID), document);
      };
      if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", attach);
      } else {
        attach();
      }

      // Enhanced navigation or a future shell change can replace the modal element. The DOM
      // marker intentionally belongs to the old element in that case; this observer wires the
      // replacement once, while the window-level guard still prevents duplicate script setup.
      if (typeof MutationObserver === "function") {
        var observerRoot = document.documentElement || document.body || document;
        var observer = new MutationObserver(function () { attach(); });
        observer.observe(observerRoot, { childList: true, subtree: true });
      }
    }
  }

  // Node/CommonJS export for the dependency-free validation unit tests; the productive
  // browser path only uses the wiring above.
  if (typeof module !== "undefined" && module.exports) {
    module.exports = {
      internals: {
        STATES: STATES,
        STATE_CLASS_PREFIX: STATE_CLASS_PREFIX,
        ACTIVE_CLASS: ACTIVE_CLASS,
        BLOCKING_STATES: BLOCKING_STATES,
        stateFromClasses: stateFromClasses,
        matchesState: matchesState,
        applyState: applyState,
        isBlockingState: isBlockingState,
        setAppInert: setAppInert,
        restoreFocus: restoreFocus,
        automaticReconnectActive: automaticReconnectActive,
        runManualOperation: runManualOperation,
        wire: wire,
        MODAL_ID: MODAL_ID
      }
    };
  }
})();
