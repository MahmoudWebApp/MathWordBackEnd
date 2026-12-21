// File: MathWorldAPI/Services/CaptchaChallengePage.cs
// Description: Static assets of the backend-hosted CAPTCHA challenge page.
//
// v002: the widget logic lives here as a single static template whose only
// dynamic part is one JSON document ("__CONFIG__") built from validated
// values (the action is enum-checked, the site key is charset-checked, and
// the two status strings are ours). The smoke test renders this template and
// validates the result with `node --check`; v001 interpolated values into a
// hand-minified script and shipped a syntax error to every WebView load.
//
// Security notes:
// - The inline script carries a per-response CSP nonce ({NONCE}); no secrets
//   are embedded (the Turnstile site key is public by design).
// - The token reaches the Flutter app through the MathWorldCaptcha JS
//   channel; "mw:expired" signals an expired/timed-out widget so the app
//   reloads instead of submitting a dead token.

namespace MathWorldAPI.Services;

public static class CaptchaChallengePage
{
    /// <summary>Turnstile loader tag; render=explicit keeps the widget ours.</summary>
    public const string LoaderTag =
        "<script src=\"https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit\" defer></script>";

    /// <summary>
    /// Inline widget logic. __CONFIG__ is replaced with a JSON object
    /// (siteKey, action, language, unavailable, expired); {NONCE} is replaced
    /// with the per-response CSP nonce. Pure JavaScript: `node --check`-clean.
    /// </summary>
    public const string Script = """
window.addEventListener('load', function () {
  var cfg = __CONFIG__;
  var status = document.getElementById('status');
  function showUnavailable() {
    if (status) { status.textContent = cfg.unavailable; }
  }
  function deliver(value) {
    if (window.MathWorldCaptcha && window.MathWorldCaptcha.postMessage) {
      window.MathWorldCaptcha.postMessage(value);
    }
  }
  if (!window.turnstile) {
    showUnavailable();
    return;
  }
  try {
    turnstile.render('#challenge', {
      sitekey: cfg.siteKey,
      action: cfg.action,
      language: cfg.language,
      size: 'flexible',
      callback: function (token) { deliver(token); },
      'expired-callback': function () {
        // The token expired unused; tell the app so it reloads the challenge
        // instead of submitting a dead token to the API.
        deliver('mw:expired');
        if (status) { status.textContent = cfg.expired; }
      },
      'timeout-callback': function () {
        deliver('mw:expired');
        if (status) { status.textContent = cfg.expired; }
      },
      'error-callback': function () { showUnavailable(); }
    });
  } catch (error) {
    showUnavailable();
  }
});
""";
}
