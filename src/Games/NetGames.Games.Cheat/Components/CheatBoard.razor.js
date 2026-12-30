// Animations and sound effects for Cheat.
// The board calls run(steps): each step can play a sound, fly cards between two elements, or deal.
//   { at: 0, sound: "play", fly: { from: "[data-seat=…]", to: "[data-pile]", count: 3 } }
// Sounds are made on the fly with the Web Audio API, so there are no audio files.

const MUTE_KEY = 'netgames.cheat.muted';
const reduceMotion = () => window.matchMedia('(prefers-reduced-motion: reduce)').matches;

export function isMuted() {
    try { return localStorage.getItem(MUTE_KEY) === '1'; } catch { return false; }
}

export function setMuted(muted) {
    try { localStorage.setItem(MUTE_KEY, muted ? '1' : '0'); } catch { /* private mode */ }
}

export function run(steps) {
    for (const step of steps ?? []) {
        setTimeout(() => {
            if (step.sound) playSound(step.sound);
            if (step.fly) fly(step.fly);
            if (step.deal) deal(step.deal);
        }, step.at ?? 0);
    }
}

// ---------------------------------------------------------------- flying cards

function centre(selector) {
    const el = document.querySelector(selector);
    if (!el) return null;
    const r = el.getBoundingClientRect();
    return { x: r.left + r.width / 2, y: r.top + r.height / 2 };
}

function makeCardBack() {
    const card = document.createElement('div');
    Object.assign(card.style, {
        position: 'fixed', left: '0', top: '0', width: '42px', height: '60px', zIndex: '3000',
        borderRadius: '6px', border: '2px solid #FFFDF8', boxSizing: 'border-box', pointerEvents: 'none',
        boxShadow: '0 4px 10px rgba(0,0,0,0.3)',
        background: 'repeating-linear-gradient(45deg, rgba(168,220,210,0.22) 0 4px, transparent 4px 10px),' +
                    'repeating-linear-gradient(-45deg, rgba(168,220,210,0.22) 0 4px, transparent 4px 10px), #246B63'
    });
    document.body.appendChild(card);
    return card;
}

// Cards glide from one element to another, one after another, then disappear.
function fly({ from, to, count = 1, stagger = 70, duration = 480 }) {
    if (reduceMotion()) return;
    const a = centre(from), b = centre(to);
    if (!a || !b) return;

    for (let i = 0; i < Math.min(count, 12); i++) {
        const card = makeCardBack();
        const spin = (Math.random() - 0.5) * 40;
        const jitter = () => (Math.random() - 0.5) * 14;
        const anim = card.animate([
            { transform: `translate(${a.x - 21}px, ${a.y - 30}px) rotate(0deg) scale(0.9)`, opacity: 0.2 },
            { transform: `translate(${a.x - 21}px, ${a.y - 30}px) rotate(0deg) scale(1)`, opacity: 1, offset: 0.1 },
            { transform: `translate(${b.x - 21 + jitter()}px, ${b.y - 30 + jitter()}px) rotate(${spin}deg) scale(1)`, opacity: 1 }
        ], { duration, delay: i * stagger, easing: 'cubic-bezier(.2,.8,.2,1)', fill: 'both' });
        anim.onfinish = () => card.remove();
    }
}

// At the start, cards fly from the middle of the table to every seat in turn, like a real deal.
function deal({ to, perSeat = 3 }) {
    if (reduceMotion() || !to?.length) return;
    let n = 0;
    for (let round = 0; round < perSeat; round++) {
        for (const seat of to) {
            const delay = n++ * 45;
            setTimeout(() => fly({ from: '[data-pile]', to: seat, count: 1, duration: 380 }), delay);
            if (n % 3 === 0) setTimeout(() => playSound('tick'), delay);
        }
    }
}

// ---------------------------------------------------------------- sounds

let ctx = null;

function audio() {
    if (!ctx) {
        const AudioContextClass = window.AudioContext || window.webkitAudioContext;
        if (!AudioContextClass) return null;
        ctx = new AudioContextClass();
    }
    if (ctx.state === 'suspended') ctx.resume(); // browsers wait for a click before playing sound
    return ctx;
}

document.addEventListener('pointerdown', () => audio(), { once: true });

function playSound(name) {
    if (isMuted()) return;
    const ac = audio();
    if (!ac) return;
    const t = ac.currentTime + 0.02;
    ({ deal: dealSound, tick, play: playCard, take, cheat, success, fail, reveal, win, lose })[name]?.(ac, t);
}

function tone(ac, { at, freq, endFreq = freq, length = 0.25, type = 'sine', volume = 0.25, attack = 0.01 }) {
    const osc = ac.createOscillator();
    const gain = ac.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(freq, at);
    if (endFreq !== freq) osc.frequency.exponentialRampToValueAtTime(endFreq, at + length);
    gain.gain.setValueAtTime(0.0001, at);
    gain.gain.exponentialRampToValueAtTime(volume, at + attack);
    gain.gain.exponentialRampToValueAtTime(0.0001, at + length);
    osc.connect(gain).connect(ac.destination);
    osc.start(at);
    osc.stop(at + length + 0.05);
}

function noise(ac, { at, length = 0.2, from = 3000, to = 800, volume = 0.25, q = 1 }) {
    const buffer = ac.createBuffer(1, Math.ceil(ac.sampleRate * length), ac.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
    const source = ac.createBufferSource();
    source.buffer = buffer;
    const filter = ac.createBiquadFilter();
    filter.type = 'bandpass';
    filter.Q.value = q;
    filter.frequency.setValueAtTime(from, at);
    filter.frequency.exponentialRampToValueAtTime(to, at + length);
    const gain = ac.createGain();
    gain.gain.setValueAtTime(volume, at);
    gain.gain.exponentialRampToValueAtTime(0.0001, at + length);
    source.connect(filter).connect(gain).connect(ac.destination);
    source.start(at);
    source.stop(at + length);
}

// One card snapping down (used while dealing)
function tick(ac, t) {
    noise(ac, { at: t, length: 0.05, from: 4000, to: 2000, volume: 0.18, q: 2 });
}

// Start of the game: a quick riffle
function dealSound(ac, t) {
    for (let i = 0; i < 6; i++) noise(ac, { at: t + i * 0.06, length: 0.05, from: 4500, to: 2200, volume: 0.16, q: 2 });
}

// Cards slid onto the pile: a soft swish and a tap
function playCard(ac, t) {
    noise(ac, { at: t, length: 0.16, from: 5000, to: 1200, volume: 0.22, q: 0.9 });
    tone(ac, { at: t + 0.13, freq: 220, endFreq: 140, length: 0.12, volume: 0.25 });
}

// Picking up the pile: a long shuffle of many cards
function take(ac, t) {
    for (let i = 0; i < 10; i++) noise(ac, { at: t + i * 0.035, length: 0.08, from: 3500, to: 1000, volume: 0.17, q: 1.2 });
    tone(ac, { at: t + 0.35, freq: 160, endFreq: 90, length: 0.25, volume: 0.25 });
}

// "Cheat!": two sharp alarm blasts
function cheat(ac, t) {
    for (const [offset, freq] of [[0, 880], [0.16, 660], [0.32, 880]]) {
        tone(ac, { at: t + offset, freq, length: 0.14, type: 'square', volume: 0.09 });
    }
}

// Your call (or your honesty) paid off
function success(ac, t) {
    [659.25, 830.61, 987.77].forEach((freq, i) =>
        tone(ac, { at: t + i * 0.08, freq, length: 0.28, type: 'triangle', volume: 0.2 }));
}

// You got it wrong and take the pile
function fail(ac, t) {
    tone(ac, { at: t, freq: 196, endFreq: 150, length: 0.45, type: 'sawtooth', volume: 0.1 });
    tone(ac, { at: t, freq: 98, endFreq: 75, length: 0.45, type: 'sine', volume: 0.25 });
}

// Someone else's challenge: cards flipping over
function reveal(ac, t) {
    for (let i = 0; i < 3; i++) noise(ac, { at: t + i * 0.07, length: 0.07, from: 3000, to: 1400, volume: 0.2, q: 1.5 });
}

function win(ac, t) {
    const notes = [523.25, 659.25, 783.99, 1046.5];
    notes.forEach((freq, i) => tone(ac, { at: t + i * 0.12, freq, length: 0.3, type: 'triangle', volume: 0.2 }));
    for (const freq of notes) tone(ac, { at: t + 0.5, freq, length: 1.2, type: 'triangle', volume: 0.12, attack: 0.03 });
}

function lose(ac, t) {
    [392.0, 311.13, 261.63].forEach((freq, i) => {
        const length = i === 2 ? 1.1 : 0.4;
        tone(ac, { at: t + i * 0.32, freq, length, type: 'triangle', volume: 0.2, attack: 0.02 });
        tone(ac, { at: t + i * 0.32, freq: freq / 2, length, type: 'sine', volume: 0.12, attack: 0.02 });
    });
}
