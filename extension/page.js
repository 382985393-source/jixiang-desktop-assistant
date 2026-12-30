// Serialized into the top frame's isolated world by the popup. No page events are dispatched.
function guidePage(session) {
  'use strict'
  if (typeof session !== 'string' || !session || self !== top || !/^https?:$/.test(location.protocol) || document.hidden ||
      document.contentType !== 'text/html') return false
  const unsafe = /密码|密钥|验证码|登录|付款|支付|银行卡|转账|钱包|pass(word|code|key)|sign[ -]?in|log[ -]?in|credit card|security code|payment|checkout|banking|wallet|verification code|\botp\b/i
  const protectedPage = () => unsafe.test(document.title) ||
    document.querySelector('input[type=password],input[autocomplete*="cc-" i],input[autocomplete*="one-time-code" i],[aria-label*="password" i],[aria-label*="密码"]')
  if (protectedPage()) return false
  const root = document.documentElement
  const start = location.href
  const roles = ['button', 'checkbox', 'tab', 'radio', 'switch']
  const clean = value => {
    const s = (value || '').trim().normalize('NFKC')
    return !s || s.length > 48 || /[\p{Cc}\p{Cf}]|@|https?:|[0-9]{6}/u.test(s) || unsafe.test(s) ? '' : s
  }
  const choices = []
  const nodes = document.querySelectorAll('button,[role=button],[role=checkbox],[role=tab],[role=radio],[role=switch]')
  if (nodes.length > 500) return false
  for (const el of nodes) {
    if (!(el instanceof HTMLElement) || !el.parentElement || el.closest('iframe,frame,input,textarea,select,[contenteditable],[hidden],[inert],[aria-hidden=true],[aria-disabled=true],:disabled') ||
        el.querySelector('input,select,textarea,[contenteditable]') ||
        !el.checkVisibility({opacityProperty: true, visibilityProperty: true})) continue
    const role = el.getAttribute('role') || 'button'
    if (!roles.includes(role)) continue
    const rect = el.getBoundingClientRect()
    if (rect.width < 4 || rect.height < 4 || rect.left < 0 || rect.top < 0 ||
        rect.right > innerWidth || rect.bottom > innerHeight ||
        !el.contains(document.elementFromPoint(rect.left + rect.width/2, rect.top + rect.height/2))) continue
    const label = clean(el.innerText)
    if (!label) continue
    const group = el.parentElement.closest('section[aria-label],nav[aria-label],fieldset[aria-label],[role=group][aria-label],[role=region][aria-label]')
    const area = group ? clean(group.getAttribute('aria-label')) : ''
    choices.push({el, rect, info: {id: choices.length + 1, label, role, area}})
    if (choices.length === 100) break
  }
  if (!choices.length) return false
  let port, layer, interval, expired, done = false
  const observer = new MutationObserver(clear)
  const events = ['pagehide', 'popstate', 'hashchange', 'resize', 'scroll', 'visibilitychange']
  function clear() {
    if (done) return
    done = true
    observer.disconnect()
    clearInterval(interval)
    clearTimeout(expired)
    for (const event of events) window.removeEventListener(event, clear, true)
    if (window.navigation) navigation.removeEventListener('navigate', clear)
    chrome.runtime.onConnect.removeListener(connect)
    if (layer) layer.remove()
    choices.length = 0
    if (port) port.disconnect()
  }
  function valid() {
    return !done && location.href === start && !document.hidden && !protectedPage() &&
      choices.every(({el,rect}) => {
        const b = el.getBoundingClientRect()
        return el.isConnected && b.x === rect.x && b.y === rect.y && b.width === rect.width && b.height === rect.height
      })
  }
  function connect(p) {
    if (p.name !== session || !p.sender || p.sender.id !== chrome.runtime.id ||
        p.sender.url !== chrome.runtime.getURL('popup.html') || port || done) return
    port = p
    port.onDisconnect.addListener(clear)
    if (!valid()) return clear()
    clearTimeout(expired)
    expired = setTimeout(clear, 45000)
    port.onMessage.addListener(message => {
      if (!valid() || !Number.isInteger(message)) return clear()
      const choice = choices.find(x => x.info.id === message)
      if (message !== 0 && !choice) return clear()
      observer.disconnect()
      try {
        if (layer) layer.remove()
        if (!choice) return
        const r = choice.rect
        layer = document.createElement('div')
        layer.setAttribute('aria-hidden', 'true')
        layer.style.cssText = 'all:initial!important;position:fixed!important;pointer-events:none!important;z-index:2147483647!important;display:block!important;box-shadow:inset 0 0 0 3px #008579!important;background:#06ab802b!important;'
        for (const [prop,n] of Object.entries({left:r.left,top:r.top,width:r.width,height:r.height}))
          layer.style.setProperty(prop, n+'px', 'important')
        const badge = document.createElement('span')
        badge.textContent = '#'+message
        badge.style.cssText = 'background:#075f56;color:white;padding:2px 5px;font:600 13px system-ui;pointer-events:none'
        layer.attachShadow({mode:'closed'}).append(badge)
        root.append(layer)
      } finally { watch() }
    })
    try { port.postMessage(choices.map(x => x.info)) } catch { clear() }
  }
  function watch() { observer.observe(document, {attributes:true, childList:true, subtree:true, characterData:true}) }
  watch()
  chrome.runtime.onConnect.addListener(connect)
  for (const event of events) window.addEventListener(event, clear, true)
  if (window.navigation) navigation.addEventListener('navigate', clear)
  interval = setInterval(() => { if (!valid()) clear() }, 200)
  expired = setTimeout(clear, 2500)
  return true
}
