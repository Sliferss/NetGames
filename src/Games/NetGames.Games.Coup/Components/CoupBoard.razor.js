// Sound effects for Coup, made on the fly with the Web Audio API: no audio files to download or license.
// The board calls playSound("coins" | "kill" | "loseCard" | "win" | "lose").
// The mute setting is remembered in this browser (localStorage).

const MUTE_KEY = 'netgames.coup.muted';
let ctx = null;

function audio() {
    if (!ctx) {
        const AudioContextClass = window.AudioContext || window.webkitAudioContext;
        if (!AudioContextClass) return null;
        ctx = new AudioContextClass();
    }
    // Browsers keep audio paused until the player has clicked something; clicking any game button counts.
    if (ctx.state === 'suspended') ctx.resume();
    return ctx;
}

// Unlock audio on the first click anywhere, so the first sound isn't lost.
document.addEventListener('pointerdown', () => audio(), { once: true });

export function isMuted() {
    try { return localStorage.getItem(MUTE_KEY) === '1'; } catch { return false; }
}

export function setMuted(muted) {
    try { localStorage.setItem(MUTE_KEY, muted ? '1' : '0'); } catch { /* private mode: just don't remember */ }
}

export function playSound(name) {
    if (isMuted()) return;
    const ac = audio();
    if (!ac) return;

    const sounds = { coins, kill, loseCard, win, lose };
    sounds[name]?.(ac, ac.currentTime + 0.02);
}

// ---------------------------------------------------------------- building blocks

// One note with a quick attack and a smooth fade.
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

// A burst of filtered noise: swooshes and impacts.
function noise(ac, { at, length = 0.3, from = 2000, to = 200, volume = 0.3, q = 1 }) {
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

// ---------------------------------------------------------------- the sounds

// You gained coins: two bright, metallic clinks.
function coins(ac, t) {
    for (const [offset, freq] of [[0, 1568], [0.09, 2093]]) {
        tone(ac, { at: t + offset, freq, length: 0.35, type: 'triangle', volume: 0.27 });
        tone(ac, { at: t + offset, freq: freq * 2.76, length: 0.18, volume: 0.07 }); // the "ring" of a coin
    }
}

// Your Coup or assassination landed: a sharp swish, then a heavy thud.
function kill(ac, t) {
    noise(ac, { at: t, length: 0.18, from: 6000, to: 900, volume: 0.22, q: 0.8 });
    tone(ac, { at: t + 0.12, freq: 140, endFreq: 45, length: 0.45, type: 'sine', volume: 0.45 });
    noise(ac, { at: t + 0.12, length: 0.25, from: 400, to: 80, volume: 0.25, q: 0.7 });
}

// You lost an influence: a card flip, then a falling tone.
function loseCard(ac, t) {
    noise(ac, { at: t, length: 0.12, from: 3000, to: 1200, volume: 0.3, q: 1.5 });
    tone(ac, { at: t + 0.08, freq: 392, endFreq: 196, length: 0.55, type: 'sawtooth', volume: 0.12 });
    tone(ac, { at: t + 0.08, freq: 196, endFreq: 98, length: 0.6, type: 'sine', volume: 0.3 });
}

// You won: a rising fanfare ending on a held chord.
function win(ac, t) {
    const notes = [523.25, 659.25, 783.99, 1046.5]; // C5 E5 G5 C6
    notes.forEach((freq, i) => tone(ac, { at: t + i * 0.12, freq, length: 0.3, type: 'triangle', volume: 0.2 }));
    const chordAt = t + notes.length * 0.12;
    for (const freq of [523.25, 659.25, 783.99, 1046.5]) {
        tone(ac, { at: chordAt, freq, length: 1.2, type: 'triangle', volume: 0.12, attack: 0.03 });
    }
    coins(ac, chordAt + 0.05);
}

// You lost: three slow notes falling in a minor key.
function lose(ac, t) {
    const notes = [392.0, 311.13, 261.63]; // G4 Eb4 C4
    notes.forEach((freq, i) => {
        tone(ac, { at: t + i * 0.32, freq, length: i === notes.length - 1 ? 1.1 : 0.4, type: 'triangle', volume: 0.2, attack: 0.02 });
        tone(ac, { at: t + i * 0.32, freq: freq / 2, length: i === notes.length - 1 ? 1.1 : 0.4, type: 'sine', volume: 0.12, attack: 0.02 });
    });
}
