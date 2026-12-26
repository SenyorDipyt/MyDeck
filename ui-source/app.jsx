import React, {useState, useEffect, useRef} from 'react';
import {createRoot} from 'react-dom/client';
import {_, setLang, HELP} from './i18n';

const token = location.hash.slice(1) || window.name; window.name = token;
const api = (path, body) => fetch('/api/' + path, {method: 'POST', headers: {'X-Token': token}, body: JSON.stringify(body || {})}).then(r => { if (!r.ok) throw 0; return r.json(); });

// [подпись, скан-код, ширина]; 0x100 = расширенная клавиша
const row = s => s.split(' ').map(x => { const [n, c, w] = x.split(':'); return [n.replace('_', ' '), parseInt(c, 16), +w || 1]; });
const MAIN = [
  'Esc:1 F1:3b F2:3c F3:3d F4:3e F5:3f F6:40 F7:41 F8:42 F9:43 F10:44 F11:57 F12:58',
  '`:29 1:2 2:3 3:4 4:5 5:6 6:7 7:8 8:9 9:a 0:b -:c =:d ⌫:e:2',
  'Tab:f:1.5 Q:10 W:11 E:12 R:13 T:14 Y:15 U:16 I:17 O:18 P:19 [:1a ]:1b \\:2b:1.5',
  'Caps:3a:1.75 A:1e S:1f D:20 F:21 G:22 H:23 J:24 K:25 L:26 ;:27 \':28 Enter:1c:2.25',
  'Shift:2a:2.25 Z:2c X:2d C:2e V:2f B:30 N:31 M:32 ,:33 .:34 /:35 Shift:36:2.75',
  'Ctrl:1d:1.5 Win:15b:1.25 Alt:38:1.25 Пробел:39:7 Alt:138:1.5 Ctrl:11d:1.5'].map(row);
const SIDE = ['Ins:152 Home:147 PgUp:149', 'Del:153 End:14f PgDn:151', '↑:148 ←:14b ↓:150 →:14d'].map(row);
const NUM = ['Num:45 /:135 *:37 -:4a', '7:47 8:48 9:49 +:4e', '4:4b 5:4c 6:4d', '1:4f 2:50 3:51 Ent:11c', '0:52:2 .:53'].map(row);

const TYPES = [['Открыть', 'notepad.exe, путь к файлу или https://…'], ['Хоткей', 'Нажмите «Записать» или введите Ctrl+Shift+M'], ['Напечатать текст', 'Текст для вставки'], ['Команда', 'python C:\\script.py'], ['Медиа', ''], ['Сменить профиль', ''], ['Цепочка действий', 'по шагу в строке:\nopen notepad.exe\nwait 1000\ntext Привет\nkey Ctrl+S'], ['Звук (.wav)', 'C:\\Sounds\\bruh.wav'], ['OBS', ''], ['Точка мыши', ''], ['Автокликер', '']];
const OBS = {SetCurrentProgramScene: 'Переключить сцену', ToggleInputMute: 'Мут источника', ToggleRecord: 'Запись вкл/выкл', ToggleRecordPause: 'Пауза записи', ToggleStream: 'Стрим вкл/выкл', SaveReplayBuffer: 'Сохранить повтор', ToggleVirtualCam: 'Виртуальная камера'};
const COLORS = ['', '#e5484d', '#30a46c', '#3b82f6', '#a855f7', '#ec4899'];
const MEDIA = {playpause: 'Пауза / пуск', next: 'Следующий трек', prev: 'Прошлый трек', mute: 'Без звука', volup: 'Громче', voldown: 'Тише'};
const THEMES = {graphite: 'Графит', paper: 'Бумага', neon: 'Неон', retro: 'Ретро', ocean: 'Океан', forest: 'Лес', sakura: 'Сакура', dracula: 'Дракула', terminal: 'Терминал', contrast: 'Контраст'};
const ICONS = ['', '🎮', '🎵', '🎙️', '🌐', '📁', '💬', '📷', '⚡', '🔇', '▶️', '⭐'];

let audio, sfxOn = true;
const TUNES = {click: [700], key: [520], save: [660, 880, 1175], del: [440, 294], err: [220, 180]};
function beep(name) {
  if (!sfxOn) return;
  audio = audio || new AudioContext(); audio.resume();
  TUNES[name].forEach((f, i) => {
    const o = audio.createOscillator(), g = audio.createGain(), t = audio.currentTime + i * 0.07;
    o.frequency.value = f; g.gain.setValueAtTime(0.08, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.09);
    o.connect(g).connect(audio.destination); o.start(t); o.stop(t + 0.1);
  });
}

const keyLabel = c => [...MAIN, ...SIDE, ...NUM].flat().find(k => 4096 + k[1] === +c)?.[0] || _('клавиша') + ' ' + (c & 511);

function Actions({name, bindings, selected, select, play, reorder}) {
  const group = useRef(null), drag = useRef(null), previous = useRef({});
  const [over, setOver] = useState(null);
  const rows = Object.entries(bindings).sort(([a,x],[b,y]) =>
    (x.position || 0) - (y.position || 0) || +a - +b);
  const order = rows.map(([k]) => k).join(',');
  React.useLayoutEffect(() => {
    const next = {};
    for (const row of group.current.children) {
      const k = row.dataset.id;
      next[k] = row.offsetTop;
      const delta = previous.current[k] - next[k];
      if (delta && !matchMedia('(prefers-reduced-motion: reduce)').matches)
        row.animate([{transform:'translateY(' + delta + 'px)'}, {transform:'none'}],
          {duration:210, easing:'cubic-bezier(.2,.8,.2,1)'});
    }
    previous.current = next;
  }, [order]);
  const clear = () => { drag.current = null; setOver(null); };
  return <div ref={group} className="actions">{rows.map(([k,b], i) => {
    const side = over === k && drag.current && drag.current.key !== k
      ? (drag.current.index < i ? ' after' : ' before') : '';
    return <div data-id={k} key={k} className={'item' + (+k === selected ? ' on' : '') + side}
      style={{borderLeftColor: b.color || 'var(--edge)'}}
      onDragOver={e => {
        if (!drag.current) return;
        e.preventDefault(); e.dataTransfer.dropEffect = 'move'; setOver(k);
      }}
      onDrop={e => {
        if (!drag.current) return;
        e.preventDefault();
        if (drag.current.key !== k) reorder(name, drag.current.key, k);
        clear();
      }}>
      <button className="grip" draggable title={_('Перетащите или используйте Alt + ↑ / ↓')}
        onDragStart={e => {
          drag.current = {key:k, index:i};
          e.dataTransfer.effectAllowed = 'move';
          e.dataTransfer.setData('text/plain', k);
          e.dataTransfer.setDragImage(e.currentTarget.parentElement, 15, 20);
        }} onDragEnd={clear}
        onKeyDown={e => {
          if (!e.altKey || !['ArrowUp','ArrowDown'].includes(e.key)) return;
          e.preventDefault();
          const dest = rows[i + (e.key === 'ArrowUp' ? -1 : 1)];
          if (dest) reorder(name, k, dest[0]);
        }}>⠿</button>
      <button className="open" onClick={() => select(k)}>
        <kbd>{keyLabel(k)}</kbd><span>{b.icon} <b>{b.label || _(TYPES[b.type][0])}</b><small>{b.value}</small></span><small>{b.count || 0}×</small>
      </button>
      <button title={_('Запустить сейчас')} onClick={() => play(b)}>▶</button>
    </div>;
  })}</div>;
}

function useFade(value) {
  const [shown, update] = useState(value);
  useEffect(() => {
    if (value || matchMedia('(prefers-reduced-motion: reduce)').matches) {
      update(value); return;
    }
    const timer = setTimeout(() => update(value), 150);
    return () => clearTimeout(timer);
  }, [value]);
  return [value || shown, value ? '' : ' closing'];
}

function App() {
  const [s, setS] = useState(null);
  const [settings, setSettings] = useState(false);
  const [edit, setEdit] = useState(true);
  const [sel, setSel] = useState(null);
  const [draft, setDraft] = useState(null);
  const [rec, setRec] = useState(false);
  const [note, setNote] = useState('');
  const [obs, setObs] = useState({scenes: [], inputs: []});
  const loadObs = () => api('obs').then(r => { setObs(r); say(r.error ? 'OBS: ' + r.error : _('OBS подключён')); beep(r.error ? 'err' : 'save'); });
  const seen = useRef(null), ref = useRef({});
  const [moving, setMoving] = useState(false);
  const [showSettings, closing] = useFade(settings);
  const [toast, fading] = useFade(note);
  const busy = useRef(false), timer = useRef(null);
  ref.current = {edit, rec, s, moving, sel, settings};
  const move = async (path, profile, key, target) => {
    if (busy.current) return;
    busy.current = true;
    try {
      const next = await api(path, {profile, key:String(key), target:String(target)});
      setS(next);
      if (!next.changed) throw Error();
      if (path === 'move') {
        setMoving(false); setSel(+target);
        say(_('Клавиша изменена')); beep('save');
      }
    } catch {
      say(_('Не удалось сохранить изменение')); beep('err');
    } finally { busy.current = false; }
  };
  const changeKey = (id, st) => {
    const current = ref.current;
    if (busy.current || current.s.profile !== st.profile) return;
    if (id === current.sel) { setMoving(false); return; }
    if (st.profiles[st.profile][id]) {
      say(_('Клавиша занята. Выберите другую.')); beep('err'); return;
    }
    move('move', st.profile, current.sel, id);
  };

  const pick = (code, st = ref.current.s) => {
    const b = st.profiles[st.profile][code];
    setSel(code); setRec(false); setDraft(b ? {...b} : {type: 0, value: '', label: '', icon: '', color: ''});
    document.activeElement?.blur();
  };
  const say = t => { clearTimeout(timer.current); setNote(t); timer.current = setTimeout(() => setNote(''), 2500); };

  useEffect(() => {
    let alive = true;
    const tick = () => api('state', {edit: (ref.current.edit || ref.current.moving) && document.hasFocus()}).then(n => {
      if (!alive) return;
      if (busy.current) return;
      setS(n);
      if (ref.current.s && ref.current.s.profile !== n.profile) {
        setSel(null); setDraft(null); setMoving(false); setRec(false);
      } else if (!ref.current.settings && seen.current !== null && n.seq !== seen.current && (ref.current.edit || ref.current.moving) && document.hasFocus()) { beep('key'); if (ref.current.moving) changeKey(n.last, n); else pick(n.last, n); }
      seen.current = n.seq;
    }).catch(() => say(_('Нет связи с MyDeck. Откройте окно из значка в трее.'))).finally(() => alive && setTimeout(tick, 250));
    tick();
    const key = e => {
      if (e.key === 'Escape' && !ref.current.rec && !busy.current) {
        setSettings(false); setMoving(false);
      }
      if (ref.current.rec) {
        e.preventDefault();
        if (/^(Control|Shift|Alt|Meta)/.test(e.code)) return;
        const names = {Escape: 'Esc', ArrowUp: 'Up', ArrowDown: 'Down', ArrowLeft: 'Left', ArrowRight: 'Right'};
        const k = names[e.code] || e.code.replace(/^(Key|Digit)/, '');
        const combo = [e.ctrlKey && 'Ctrl', e.shiftKey && 'Shift', e.altKey && 'Alt', e.metaKey && 'Win', k].filter(Boolean).join('+');
        setDraft(d => ({...d, value: combo})); setRec(false);
      } else if (!e.target.matches('input,select,textarea') && e.key !== 'Tab' && !['Enter',' '].includes(e.key)) e.preventDefault();
    };
    window.addEventListener('keydown', key);
    const click = e => { const t = e.target.closest('button,input[type=checkbox]'); if (t && !t.matches('.main')) beep(t.matches('.cap') ? 'key' : 'click'); };
    document.addEventListener('click', click);
    return () => { alive = false; window.removeEventListener('keydown', key); document.removeEventListener('click', click); };
  }, []);

  const add = line => setDraft(d => ({...d, value: (d.value ? d.value.replace(/\n+$/, '') + '\n' : '') + line}));
  const addCursor = () => { say(_('Наведите мышь, запоминаю через 3 секунды')); setTimeout(() => api('state', {}).then(n => add('move ' + n.cursor)), 3000); };
  if (!s) return <p className="load">{note || _('Загрузка…')}</p>;
  setLang(s.lang);
  sfxOn = s.sfx;
  document.documentElement.lang = s.lang;
  document.documentElement.dataset.theme = s.theme;
  const map = s.profiles[s.profile], names = Object.keys(s.profiles);
  const set = o => api('settings', o).then(setS);
  const profile = (action, name) => { setSel(null); setDraft(null); setRec(false); api('profile', {action, name}).then(setS); };
  const label = keyLabel;

  const board = rows => <div className="block">{rows.map((r, i) => <div className="row" key={i}>{r.map(([n, c, w]) => {
    const id = 4096 + c, b = map[id];
    return <button key={c} style={{'--w': w, ...(b?.color && {borderColor: b.color})}} title={b ? b.label || b.value : n} onClick={() => moving ? changeKey(id, s) : pick(id)}
      className={['cap', b && 'used', +sel === id && 'sel', s.last === id && s.age < 400 && 'hit'].filter(Boolean).join(' ')}>
      <span>{_(n)}</span>{b && <b>{b.icon || (b.label || '').slice(0, 7) || '●'}</b>}</button>;
  })}</div>)}</div>;

  return <main>
    <div inert={moving || showSettings ? "" : undefined}>
    <header>
      <img src="LOGO" alt="" width="52" height="52"/><div><h1>MyDeck</h1><p className={s.device ? 'ok' : 'warn'}>{s.detecting ? _('Нажмите клавишу на деке…') : (s.device ? _('Дека:') + ' ' + s.device : _('Дека не выбрана'))}</p></div>
      <button onClick={() => api('detect').then(setS)}>{_('Определить клавиатуру')}</button>
      <label>{_('Профиль')}{' '}<select value={s.profile} onChange={e => profile('select', e.target.value)}>{names.map(n => <option key={n}>{n}</option>)}</select></label>
      <button title={_('Новый профиль')} onClick={() => { const n = prompt(_('Название профиля')); n && profile('add', n.trim()); }}>+</button>
      {names.length > 1 && <button title={_('Удалить профиль')} onClick={() => confirm(_('Удалить профиль «') + s.profile + '»?') && profile('remove', s.profile)}>−</button>}
      <button title={_('Темы, язык, автозагрузка и OBS')} onClick={() => setSettings(true)}>{_('⚙ Настройки')}</button>
    </header>
    <div className="bar">
      {[[_('Режим настройки'), edit, setEdit, _('Пока окно активно, клавиши деки только выбираются')], [_('Пауза действий'), s.paused, v => set({paused: v}), _('Временно отключает все действия деки')]].map(([t, v, f, tip]) =>
        <label key={t} title={tip}><input type="checkbox" checked={v} onChange={e => f(e.target.checked)}/> {t}</label>)}
    </div>
    <section className="board">{board(MAIN)}{board(SIDE)}{board(NUM)}</section>
    <section className="mouse">
      <div className="fields"><h2>{_('Мышь')}</h2><span>{_('Курсор:')}{' '}<b>{s.cursor}</b></span>{s.recording && <b className="warn">{_('● идёт запись')}</b>}
        <button onClick={() => api('record').then(setS)}>{s.recording ? _('Остановить запись') : _('Записать клики')}</button>
        <button onClick={() => api('stop')}>{_('Остановить макросы')}</button></div>
      <p>{_('Ctrl+Alt+C запомнить и скопировать точку, Ctrl+Alt+V вернуть курсор, Ctrl+Alt+R запись кликов, Ctrl+Alt+S стоп.')}</p>
      <div className="fields">{Object.entries(s.points).map(([n, v]) => <span className="point" key={n}><b>№{n}</b> {v}
        {[['go', '↩', _('Вернуть курсор')], ['copy', '⧉', _('Копировать')], ['delete', '✕', _('Удалить')]].map(([a, i, t]) => <button key={a} title={t} onClick={() => api('point', {action: a, slot: n}).then(st => { setS(st); if (a === 'copy') say(_('Скопировано')); })}>{i}</button>)}</span>)}
      </div>
    </section>
    <div className="cols">
    <section className="list">
      <h2>{_('Мои действия')}</h2>
      {names.every(n => !Object.keys(s.profiles[n]).length) && <p>{_('Пока пусто. Нажмите клавишу на деке и сохраните действие.')}</p>}
      {names.filter(n => Object.keys(s.profiles[n]).length).map(n => <div key={n}>
        <p className={n === s.profile ? 'warn' : ''}>{n}{n === s.profile && _(', активный')}</p>
        <Actions name={n} bindings={s.profiles[n]} selected={n === s.profile ? sel : null}
          reorder={(profile,key,target) => move('order', profile, key, target)}
          select={k => api('profile', {action:'select', name:n}).then(st => { setS(st); pick(+k, st); })}
          play={b => {
            const late = [1,2,6,10].includes(b.type);
            if (late) say(_('Запуск через 3 секунды'));
            setTimeout(() => api('test', {binding:b}), late ? 3000 : 0);
          }}/>
      </div>)}
    </section>
    {draft ? <section className="editor" key={sel}>
      <div className="fields heading"><h2>{_('Клавиша')} {label(sel)}</h2>
        {map[sel] && <button className="change" disabled={s.detecting} onClick={() => {
          setRec(false); setNote('');
          api('state', {edit:true}).then(st => {
            if (st.profile !== s.profile || !st.profiles[st.profile][sel]) return;
            seen.current = st.seq; setMoving(true);
          }).catch(() => say(_('Не удалось сохранить изменение')));
        }}>⇄ {_('Изменить клавишу')}</button>}
      </div>
      <div className="fields">
        <select value={draft.type} onChange={e => setDraft({...draft, type: +e.target.value, value: ''})}>{TYPES.map(([t], i) => <option key={t} value={i}>{_(t)}</option>)}</select>
        {draft.type === 9 ? (() => {
          const [act = '', slot = ''] = draft.value.split('|');
          const put = (a, n) => setDraft({...draft, value: a + '|' + n});
          return <><select value={act || ''} onChange={e => put(e.target.value, slot || '1')}><option value="">{_('Что сделать…')}</option><option value="save">{_('Запомнить позицию')}</option><option value="go">{_('Вернуть курсор')}</option><option value="goclick">{_('Вернуть и кликнуть')}</option></select>
            <label>{_('Точка №')}{' '}<input type="number" min="1" value={slot} onChange={e => put(act || 'go', e.target.value)}/></label></>;
        })() : draft.type === 10 ? (() => {
          const [btn = 'left', ms = '100', count = '0'] = draft.value.split('|');
          const put = (a, b, c) => setDraft({...draft, value: [a || 'left', b, c].join('|')});
          return <><select value={btn || 'left'} onChange={e => put(e.target.value, ms, count)}><option value="left">{_('Левая')}</option><option value="right">{_('Правая')}</option><option value="middle">{_('Средняя')}</option></select>
            <label>{_('Интервал, мс')}{' '}<input type="number" min="20" value={ms} onChange={e => put(btn, e.target.value, count)}/></label>
            <label>{_('Кликов (0 = без конца)')}{' '}<input type="number" min="0" value={count} onChange={e => put(btn, ms, e.target.value)}/></label>
            {!draft.value && <button onClick={() => put('left', '100', '0')}>{_('Взять эти значения')}</button>}</>;
        })() : draft.type === 8 ? (() => {
          const [req, arg = ''] = draft.value.split('|');
          const items = req === 'SetCurrentProgramScene' ? obs.scenes : req === 'ToggleInputMute' ? obs.inputs : null;
          return <><select value={req} onChange={e => setDraft({...draft, value: e.target.value})}><option value="">{_('Команда…')}</option>{Object.entries(OBS).map(([v, n]) => <option key={v} value={v}>{_(n)}</option>)}</select>
            {items && <select className="grow" value={arg} onChange={e => setDraft({...draft, value: req + '|' + e.target.value})}><option value="">{_('Выберите…')}</option>{[...new Set([...items, arg].filter(Boolean))].map(n => <option key={n}>{n}</option>)}</select>}
            <button onClick={loadObs}>{_('Подключить OBS')}</button></>;
        })() : draft.type === 6 ? <textarea className="grow" rows="5" value={draft.value} placeholder={_(TYPES[6][1])} onChange={e => setDraft({...draft, value: e.target.value})}/> : draft.type === 4 || draft.type === 5 ? <select className="grow" value={draft.value} onChange={e => setDraft({...draft, value: e.target.value})}><option value="">{_('Выберите…')}</option>{draft.type === 4 ? Object.entries(MEDIA).map(([v, n]) => <option key={v} value={v}>{_(n)}</option>) : names.map(n => <option key={n}>{n}</option>)}</select>
          : <input className="grow" value={draft.value} placeholder={_(TYPES[draft.type][1])} onChange={e => setDraft({...draft, value: e.target.value})}/>}
        {draft.type === 1 && <button onClick={() => { setRec(!rec); document.activeElement.blur(); }}>{rec ? _('Жду сочетание…') : _('Записать')}</button>}
      </div>
      <p className="help">{_(HELP[draft.type])}</p>
      {draft.type === 6 && <div className="fields tools">
        <button onClick={addCursor}>{_('+ позиция мыши')}</button><button onClick={() => add('click left_(')}>{_('+ клик')}</button><button onClick={() => add(')click right')}>{_('+ правый клик')}</button>
        <button onClick={() => add('click left 2_(')}>{_('+ двойной')}</button><button onClick={() => add(')scroll -3_(')}>{_('+ прокрутка')}</button><button onClick={() => add(')wait 500')}>{_('+ пауза')}</button>
        <button disabled={!s.record || s.recording} onClick={() => add(s.record)}>{_('+ записанные клики')}</button>
      </div>}
      <div className="fields">
        <input value={draft.label} placeholder={_('Подпись')} onChange={e => setDraft({...draft, label: e.target.value})}/>
        <select value={draft.icon} onChange={e => setDraft({...draft, icon: e.target.value})}>{ICONS.map(i => <option key={i} value={i}>{i || _('Без значка')}</option>)}</select>
        {COLORS.map(c => <button key={c} title={c ? _('Цвет клавиши') : _('Без цвета')} className={'dot' + ((draft.color || '') === c ? ' on' : '')} style={{background: c || 'transparent'}} onClick={() => setDraft({...draft, color: c})}/>)}
        <button className="main" disabled={!draft.value} onClick={() => api('bind', {key: String(sel), binding: draft}).then(n => { setS(n); say(_('Сохранено')); beep('save'); })}>{_('Сохранить')}</button>
        <button disabled={!draft.value} onClick={() => { say(_('Запуск через 3 секунды')); setTimeout(() => api('test', {binding: draft}), 3000); }}>{_('Проверить')}</button>
        <button disabled={!map[sel]} onClick={() => api('bind', {key: String(sel)}).then(n => { setS(n); setDraft({type: 0, value: '', label: '', icon: '', color: ''}); say(_('Удалено')); beep('del'); })}>{_('Удалить')}</button>
      </div>
    </section> : <p className="hint">{_('Нажмите клавишу на деке или щёлкните по ней здесь, чтобы назначить действие.')}</p>}
    </div>
    </div>
    {moving && <div className="overlay">
      <section className="modal move" role="dialog" aria-modal="true">
        <div className="fields"><h2>{_('Изменить клавишу')} · {label(sel)}</h2>
          <button autoFocus onClick={() => !busy.current && setMoving(false)}>{_('Отмена')}</button></div>
        <p>{_('Выберите свободную клавишу на экране или нажмите её на деке')}</p>
        <section className="board">{board(MAIN)}{board(SIDE)}{board(NUM)}</section>
      </section>
    </div>}
    {showSettings && <div className={'overlay' + closing} onClick={e => e.target === e.currentTarget && setSettings(false)}><section className="modal" role="dialog" aria-modal="true">
      <div className="fields"><h2>{_('Настройки')}</h2><button className="close" title={_('Закрыть (Esc)')} onClick={() => setSettings(false)}>✕</button></div>
      <h3>{_('Тема')}</h3>
      <div className="themes">{Object.entries(THEMES).map(([v, n]) => <button key={v} data-theme={v} className={s.theme === v ? 'on' : ''} onClick={() => set({theme: v})}>{_(n)}<i/></button>)}</div>
      <h3>{_('Язык')}</h3>
      <div className="fields">{[['ru', 'Русский'], ['en', 'English'], ['uk', 'Українська']].map(([v, n]) => <button key={v} className={s.lang === v ? 'main' : ''} onClick={() => set({lang: v})}>{n}</button>)}</div>
      <h3>{_('Общие')}</h3>
      {[[_('Звуки программы'), s.sfx, 'sfx', _('Сигналы при настройке, определении клавиатуры и записи')], [_('Запускать вместе с Windows'), s.autostart, 'autostart', _('Программа стартует в трее при входе в систему')], [_('Звук при нажатии'), s.sound, 'sound', _('Системный сигнал на каждое нажатие деки')], [_('Подсказка на экране'), s.osd, 'osd', _('Показывает название действия внизу экрана')]].map(([t, v, k, tip]) =>
        <label className="opt" key={k}><input type="checkbox" checked={v} onChange={e => set({[k]: e.target.checked})}/> {t}<small>{tip}</small></label>)}
      <h3>OBS</h3>
      <p>{_('В OBS: Сервис → Настройки сервера WebSocket.')}</p>
      <div className="fields">
        <input type="password" placeholder={s.obsSet ? _('Пароль сохранён') : _('Пароль WebSocket')} onBlur={e => e.target.value && set({obsPassword: e.target.value})}/>
        <label>{_('Порт')}{' '}<input type="number" defaultValue={s.obsPort} onBlur={e => set({obsPort: +e.target.value || 4455})}/></label>
        <button onClick={loadObs}>{_('Проверить связь')}</button>
      </div>
    </section></div>}
    {toast && <div className={'toast' + fading} role="status">{toast}</div>}
  </main>;
}
createRoot(document.getElementById('root')).render(<App/>);
