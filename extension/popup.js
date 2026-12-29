'use strict'
const get = id => document.getElementById(id)
let en = !navigator.language.startsWith('zh'), rows = [], port, selected = 0, state = 'opening'
const t = (zh, english) => en ? english : zh
function render() {
  get('credit').textContent = t('即象桌面助手 · 社区许可 1.0', 'Jixiang Desktop Assistant · Community License 1.0') + ' · © 2026 Jixiang Desktop Assistant contributors'
  document.documentElement.lang = en ? 'en' : 'zh-CN'
  get('title').textContent = t('本页指引', 'Page guide')
  get('language').textContent = en ? '中文' : 'English'
  get('end').textContent = t('结束', 'End')
  const hint = t('筛选名称或区域', 'Filter by label or section')
  get('filter').placeholder = hint
  get('filter').setAttribute('aria-label', hint)
  get('filter').disabled = state !== 'ready'
  get('status').textContent = {
    opening: t('正在核对本页…', 'Checking this page…'),
    blocked: t('本页不可用或无可见控件。可使用桌面指引。', 'Unavailable or no visible controls. Try the desktop guide.'),
    ready: t('点选仅标记，关闭后清除。', 'Select to highlight. Close to clear.'),
    ended: t('已结束。请重新打开指引。', 'Session ended. Reopen to refresh.')
  }[state]
  const q = get('filter').value.trim().toLowerCase()
  const matches = rows.filter(x => [x.label,x.area,'#'+x.id].some(v => v.toLowerCase().includes(q)))
  get('list').replaceChildren()
  const names = {button:'按钮',checkbox:'勾选框',radio:'单选项',switch:'开关',tab:'标签页'}
  for (const x of matches) {
    const b = document.createElement('button')
    b.type = 'button'
    b.textContent = '#'+x.id
    const text = document.createElement('span')
    text.textContent = x.label
    const extra = document.createElement('small')
    extra.textContent = [en ? x.role : names[x.role],x.area].filter(Boolean).join(' · ')
    text.append(extra)
    b.append(text)
    b.setAttribute('aria-pressed', String(x.id === selected))
    b.onclick = () => {
      if (state !== 'ready') return
      selected = x.id
      for (const node of get('list').children) node.setAttribute('aria-pressed', String(node === b))
      port.postMessage(selected)
    }
    get('list').append(b)
  }
  get('summary').textContent = rows.length ? matches.length+' / '+rows.length : ''
}
function end(reason) {
  const active = port
  port = null
  rows = []
  selected = 0
  state = reason
  get('filter').value = ''
  render()
  if (active) active.disconnect()
}
get('end').onclick = () => { end('ended'); window.close() }
get('language').onclick = () => { en = !en; render() }
get('filter').oninput = () => {
  selected = 0
  if (port) port.postMessage(0)
  render()
}
async function begin() {
  render()
  try {
    const [tab] = await chrome.tabs.query({active:true,currentWindow:true})
    const [frame] = await chrome.scripting.executeScript({target:{tabId:tab.id,frameIds:[0]},func:guidePage})
    if (!frame.result || !frame.documentId) return end('blocked')
    port = chrome.tabs.connect(tab.id,{name:'local-guide', documentId:frame.documentId})
    port.onDisconnect.addListener(() => { void chrome.runtime.lastError; if (port) end('ended') })
    port.onMessage.addListener(items => {
      if (!port || state !== 'opening' || !Array.isArray(items)) return end('ended')
      rows = items
      state = 'ready'
      render()
      get('filter').focus()
    })
    setTimeout(() => { if (state === 'opening') end('ended') }, 3000)
  } catch { end('blocked') }
}
begin()
