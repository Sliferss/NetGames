// Sound effects for Castle Duel, made on the fly with the Web Audio API (no audio files).
// The board calls playAll(["build", "turn"]): each name plays a short moment after the one before.

const MUTE_KEY = 'netgames.castleduel.muted';
let ctx = null;

export function isMuted() {
    try { return localStorage.getItem(MUTE_KEY) === '1'; } catch { return false; }
}

export function setMuted(muted) {
    try { localStorage.setItem(MUTE_KEY, muted ? '1' : '0'); } catch { /* private mode */ }
}

export function playAll(names) {
    if (isMuted()) return;
    const ac = audio();
    if (!ac) return;
    const sounds = { build, attack, magic, discard, turn, win, lose };
    let t = ac.currentTime + 0.02;
    for (const name of names ?? []) {
        sounds[name]?.(ac, t);
        t += 0.35;
    }
}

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

// Building card: three stone knocks
function build(ac, t) {
    for (let i = 0; i < 3; i++) {
        noise(ac, { at: t + i * 0.11, length: 0.07, from: 1800, to: 600, volume: 0.3, q: 2 });
        tone(ac, { at: t + i * 0.11, freq: 180 - i * 15, length: 0.08, volume: 0.2 });
    }
}

// Attack card: a whoosh and a crash
function attack(ac, t) {
    noise(ac, { at: t, length: 0.22, from: 5000, to: 700, volume: 0.22, q: 0.8 });
    tone(ac, { at: t + 0.18, freq: 130, endFreq: 45, length: 0.4, volume: 0.45 });
    noise(ac, { at: t + 0.18, length: 0.3, from: 900, to: 120, volume: 0.3, q: 0.7 });
}

// Magic card: a rising sparkle
function magic(ac, t) {
    [880, 1175, 1568, 2093].forEach((freq, i) =>
        tone(ac, { at: t + i * 0.06, freq, length: 0.35, type: 'triangle', volume: 0.12 }));
    tone(ac, { at: t, freq: 440, endFreq: 880, length: 0.45, type: 'sine', volume: 0.08 });
}

// Discarding: a quick card flick
function discard(ac, t) {
    noise(ac, { at: t, length: 0.14, from: 4500, to: 1500, volume: 0.22, q: 1 });
}

// It's your turn: a soft two-note chime
function turn(ac, t) {
    tone(ac, { at: t, freq: 659.25, length: 0.25, type: 'triangle', volume: 0.12 });
    tone(ac, { at: t + 0.12, freq: 987.77, length: 0.35, type: 'triangle', volume: 0.12 });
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
