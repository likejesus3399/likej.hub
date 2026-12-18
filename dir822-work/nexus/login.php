HTTP/1.1 200 OK
Content-Type: text/html; charset=utf-8
Cache-Control: no-store

<!doctype html>
<html lang="zh-Hant">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <meta name="color-scheme" content="dark">
  <title>LIKEJ · 登入</title>
  <link rel="stylesheet" href="styles.css">
</head>
<body class="login-body">
  <div class="ambient login-ambient" aria-hidden="true"></div>
  <main class="login-shell">
    <section class="login-hero">
      <div class="hero-brand">
        <div class="brand-mark" aria-hidden="true">
          <svg viewBox="0 0 48 48" fill="none"><path d="M24 3 42 13.5v21L24 45 6 34.5v-21L24 3Z" stroke="url(#lg1)" stroke-width="2"/><path d="M24 11 34.5 17v12L24 35 13.5 29V17L24 11Z" fill="url(#lg2)" fill-opacity=".18" stroke="url(#lg1)" stroke-width="1.5"/><circle cx="24" cy="23" r="3" fill="#22d3ee"/><defs><linearGradient id="lg1" x1="6" y1="3" x2="42" y2="45"><stop stop-color="#22d3ee"/><stop offset="1" stop-color="#8b5cf6"/></linearGradient><linearGradient id="lg2" x1="13" y1="11" x2="35" y2="35"><stop stop-color="#22d3ee"/><stop offset="1" stop-color="#3b82f6"/></linearGradient></defs></svg>
        </div>
        <div class="brand-text"><strong>LIKEJ</strong><span>DIR-822 C1 · 自訂控制中心</span></div>
      </div>
      <div class="hero-copy">
        <span class="eyebrow">NEXT-GEN ROUTER INTERFACE</span>
        <h1>您的網路，<br><span class="gradient-text">盡在掌控之中。</span></h1>
        <p>專為 D-Link DIR-822 C1 重新設計的控制中心，整合即時系統監控、雙頻 Wi-Fi 管理、網站過濾、Port Forwarding 與進階診斷工具。</p>
      </div>
      <div class="hero-orbit" aria-hidden="true">
        <div class="orbit orbit-1"><span></span></div>
        <div class="orbit orbit-2"><span></span></div>
        <div class="orbit orbit-3"><span></span></div>
        <div class="orbit-core">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><rect x="3" y="4" width="18" height="6" rx="2"/><rect x="3" y="14" width="18" height="6" rx="2"/><circle cx="7" cy="7" r="1" fill="currentColor"/><circle cx="7" cy="17" r="1" fill="currentColor"/><path d="M12 7h5M12 17h5"/></svg>
        </div>
      </div>
      <div class="hero-metrics">
        <div><strong>2.4G + 5G</strong><span>雙頻 Wi-Fi</span></div>
        <div><strong>HNAP</strong><span>加密登入驗證</span></div>
        <div><strong>RTL8197D</strong><span>Hardware platform</span></div>
      </div>
    </section>
    <section class="login-panel">
      <div class="login-card">
        <div class="login-head">
          <span class="eyebrow">SECURE ACCESS</span>
          <h2>歡迎回來</h2>
          <p>登入以管理您的 DIR-822 C1 路由器。</p>
        </div>
        <form id="loginForm" novalidate>
          <div class="field">
            <label for="username">管理員帳號</label>
            <div class="input-wrap">
              <span class="input-icon"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/></svg></span>
              <input id="username" name="username" type="text" autocomplete="username" value="admin" readonly>
            </div>
          </div>
          <div class="field">
            <label for="password">管理員密碼</label>
            <div class="input-wrap">
              <span class="input-icon"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><rect x="4" y="10" width="16" height="10" rx="2"/><path d="M8 10V7a4 4 0 0 1 8 0v3"/></svg></span>
              <input id="password" name="password" type="password" autocomplete="current-password" placeholder="請輸入管理員密碼" required autofocus>
              <button type="button" class="input-action" id="togglePassword" aria-label="顯示密碼">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6S2 12 2 12Z"/><circle cx="12" cy="12" r="2.5"/></svg>
              </button>
            </div>
          </div>
          <div class="login-row">
            <label class="check-label"><input type="checkbox" id="rememberMe" checked><span>記住登入狀態</span></label>
            <span class="muted small">HNAP 加密驗證</span>
          </div>
          <div class="form-error" id="loginError" role="alert"></div>
          <button class="btn btn-primary btn-lg btn-block" id="loginBtn" type="submit">
            <span>登入控制中心</span>
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M5 12h14M13 6l6 6-6 6"/></svg>
          </button>
        </form>
        <div class="login-foot">
          <span class="status-dot"></span>
          <span>與路由器建立安全連線 · 192.168.0.1</span>
        </div>
      </div>
      <p class="login-note">Firmware v3.15B02-custom · DIR-822 C1 · RTL8197D</p>
    </section>
  </main>
  <script src="hmac_md5.js"></script>
  <script>
    (function () {
      var form = document.getElementById('loginForm');
      var pwd = document.getElementById('password');
      var err = document.getElementById('loginError');
      var toggle = document.getElementById('togglePassword');
      var btn = document.getElementById('loginBtn');
      var remember = document.getElementById('rememberMe');

      function getText(xml, name) {
        var list = xml.getElementsByTagName(name);
        if (list && list.length) return String(list[0].textContent || '').trim();
        var all = xml.getElementsByTagName('*');
        for (var i = 0; i < all.length; i++) {
          if ((all[i].localName || all[i].nodeName) === name) return String(all[i].textContent || '').trim();
        }
        return '';
      }

      function hmacUpper(key, msg) {
        return String(hex_hmac_md5(key, msg)).toUpperCase();
      }

      function loginRequest(action, loginPassword, key, cookie) {
        var ts = Math.floor(Date.now() / 1000) % 2000000000;
        var soapAction = '"http://purenetworks.com/HNAP1/Login"';
        var auth = hmacUpper(key || 'withoutloginkey', ts + soapAction) + ' ' + ts;
        var inner = '<Action>' + action + '</Action><Username>Admin</Username><LoginPassword>' + (loginPassword || '') + '</LoginPassword><Captcha></Captcha>';
        var body = '<?xml version="1.0" encoding="utf-8"?>' +
          '<soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">' +
          '<soap:Body><Login xmlns="http://purenetworks.com/HNAP1/">' + inner + '</Login></soap:Body></soap:Envelope>';
        return fetch('/HNAP1/', {
          method: 'POST',
          credentials: 'same-origin',
          headers: {
            'Content-Type': 'text/xml; charset=utf-8',
            'SOAPAction': soapAction,
            'HNAP_AUTH': auth
          },
          body: body
        }).then(function (res) {
          return res.text().then(function (text) {
            if (!res.ok && res.status !== 200) throw new Error('HTTP ' + res.status);
            return new DOMParser().parseFromString(text, 'application/xml');
          });
        });
      }

      toggle.addEventListener('click', function () {
        var show = pwd.type === 'password';
        pwd.type = show ? 'text' : 'password';
        toggle.setAttribute('aria-label', show ? '隱藏密碼' : '顯示密碼');
      });

      form.addEventListener('submit', function (e) {
        e.preventDefault();
        var password = pwd.value;
        if (!password) {
          err.textContent = '請輸入管理員密碼。';
          pwd.focus();
          return;
        }
        err.textContent = '';
        btn.disabled = true;
        btn.classList.add('loading');
        btn.innerHTML = '<span class="spinner"></span><span>驗證身分中…</span>';
        var challenge = '', cookie = '', publicKey = '', privateKey = '';
        loginRequest('request', '', 'withoutloginkey', '').then(function (xml) {
          challenge = getText(xml, 'Challenge');
          cookie = getText(xml, 'Cookie');
          publicKey = getText(xml, 'PublicKey');
          if (!challenge || !cookie || !publicKey) {
            var msg = getText(xml, 'LoginResult') || getText(xml, 'message') || '無法取得 HNAP 驗證資訊';
            throw new Error(msg);
          }
          privateKey = hmacUpper(publicKey + password, challenge);
          var loginPassword = hmacUpper(privateKey, challenge);
          return loginRequest('login', loginPassword, privateKey, cookie).then(function (xml2) {
            var result = (getText(xml2, 'LoginResult') || '').toUpperCase();
            if (result === 'FAILED' || result === 'ERROR') {
              throw new Error('密碼錯誤或登入失敗');
            }
            if (!result) throw new Error('路由器未回傳登入結果');
            document.cookie = 'uid=' + encodeURIComponent(cookie) + '; path=/; max-age=' + (remember.checked ? '86400' : '3600') + '; SameSite=Lax';
            sessionStorage.setItem('Cookie', cookie);
            sessionStorage.setItem('PrivateKey', privateKey);
            sessionStorage.setItem('Username', 'Admin');
            btn.innerHTML = '<span>登入成功，正在載入…</span>';
            setTimeout(function () { window.location.href = 'index.html'; }, 300);
          });
        }).catch(function (ex) {
          err.textContent = ex && ex.message ? ex.message : '無法連線到路由器，請檢查網路連線。';
          btn.disabled = false;
          btn.classList.remove('loading');
          btn.innerHTML = '<span>登入控制中心</span><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M5 12h14M13 6l6 6-6 6"/></svg>';
        });
      });
    })();
  </script>
</body>
</html>
