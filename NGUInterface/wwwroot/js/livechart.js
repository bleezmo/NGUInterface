// Draws the Live page: one session's price and volume per minute, or the portfolio's value, on a shared time axis from the open to the close with one
// crosshair. Calling render again with newer bars redraws in place and keeps the crosshair where it was.
import { M, niceTicks, readColors, setup, tickLabel } from "./stockcharts.js";

const FONT = "11px system-ui, -apple-system, 'Segoe UI', sans-serif";
const MINUTE = 60_000;
const state = new WeakMap();
const time = ms => new Date(ms).toLocaleTimeString(undefined, { hour: "numeric", minute: "2-digit" });
const price = v => v.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });

export function render(root, data) {
    let s = state.get(root);
    if (!s) { s = attach(root); }
    if (s.data?.symbol !== data.symbol || s.data?.open !== data.open) { hide(s); }
    s.data = data;
    draw(s);
    if (s.time != null) { point(s, s.time); }
}

export function dispose(root) {
    const s = state.get(root);
    if (!s) return;
    s.resize.disconnect();
    s.media.removeEventListener("change", s.onScheme);
    for (const c of s.charts) {
        c.overlay.removeEventListener("pointermove", c.onMove);
        c.overlay.removeEventListener("pointerleave", c.onLeave);
    }
    state.delete(root);
}

function attach(root) {
    const charts = [...root.querySelectorAll("[data-chart]")].map(el => ({
        kind: el.dataset.chart, el, base: el.querySelector("canvas.base"), overlay: el.querySelector("canvas.overlay"),
    }));
    const s = { root, charts, tooltip: root.querySelector(".chart-tooltip"), data: null, time: null, index: null };
    const redraw = () => { if (s.data) { draw(s); } };
    s.resize = new ResizeObserver(redraw);
    s.media = window.matchMedia("(prefers-color-scheme: dark)");
    s.onScheme = redraw;
    s.media.addEventListener("change", s.onScheme);
    for (const c of charts) {
        s.resize.observe(c.el);
        c.onMove = e => {
            const x = e.clientX - c.overlay.getBoundingClientRect().left;
            if (!c.g || x < M.left - 4 || x > M.left + c.g.plotW + 4) { hide(s); return; }
            s.pointer = { x: e.clientX - s.root.getBoundingClientRect().left, y: e.clientY - s.root.getBoundingClientRect().top };
            point(s, s.data.open + ((x - M.left) / c.g.plotW) * (s.data.close - s.data.open) - MINUTE / 2);
        };
        c.onLeave = () => hide(s);
        c.overlay.addEventListener("pointermove", c.onMove);
        c.overlay.addEventListener("pointerleave", c.onLeave);
    }
    state.set(root, s);
    return s;
}

// The middle of a minute, so a volume bar and the price point above it line up.
const xOf = (s, g, ms) => M.left + ((ms + MINUTE / 2 - s.data.open) / (s.data.close - s.data.open)) * g.plotW;

function draw(s) {
    s.colors = readColors(s.root);
    for (const c of s.charts) {
        const g = c.g = setup(c.base, c.el);
        if (g.plotW <= 20 || s.data.bars.length === 0) { c.g = null; continue; }
        c.kind === "price" ? drawPrice(s, c, g) : drawVolume(s, c, g);
        drawTimes(s, g);
    }
    drawOverlays(s);
}

function drawGrid(s, g, min, max, yOf, count) {
    const { ctx } = g;
    ctx.font = FONT;
    ctx.textBaseline = "middle";
    ctx.textAlign = "right";
    ctx.lineWidth = 1;
    const { ticks, step } = niceTicks(min, max, count);
    for (const t of ticks) {
        const y = Math.round(yOf(t)) + 0.5;
        ctx.strokeStyle = s.colors.grid;
        ctx.beginPath(); ctx.moveTo(M.left, y); ctx.lineTo(M.left + g.plotW, y); ctx.stroke();
        ctx.fillStyle = s.colors.text;
        ctx.fillText(max >= 10_000 && count === 3 ? t.toLocaleString(undefined, { notation: "compact" }) : tickLabel(t, step), M.left - 8, y);
    }
}

function drawPrice(s, c, g) {
    const { ctx } = g, bars = s.data.bars;
    let min = Infinity, max = -Infinity;
    for (const b of bars) { min = Math.min(min, b.close); max = Math.max(max, b.close); }
    const pad = (max - min) * 0.08 || max * 0.001 || 1;
    min -= pad; max += pad;
    const yOf = c.yOf = v => M.top + (1 - (v - min) / (max - min)) * g.plotH;
    drawGrid(s, g, min, max, yOf, 5);
    ctx.strokeStyle = s.colors.series[0];
    ctx.lineWidth = 2;
    ctx.lineJoin = "round";
    ctx.beginPath();
    bars.forEach((b, i) => i === 0 ? ctx.moveTo(xOf(s, g, b.time), yOf(b.close)) : ctx.lineTo(xOf(s, g, b.time), yOf(b.close)));
    ctx.stroke();
    // The latest price: a dot, with its value beside it.
    const last = bars.at(-1), x = xOf(s, g, last.time), y = yOf(last.close);
    dot(ctx, x, y, s.colors.series[0], s.colors.surface);
    ctx.font = `600 ${FONT}`;
    ctx.fillStyle = s.colors.ink;
    ctx.textAlign = "left";
    ctx.textBaseline = "middle";
    ctx.fillText(s.data.portfolio ? Math.round(last.close).toLocaleString() : price(last.close), x + 9, y);
}

function drawVolume(s, c, g) {
    const { ctx } = g, bars = s.data.bars;
    const max = Math.max(...bars.map(b => b.volume)) * 1.05 || 1;
    const yOf = v => M.top + (1 - v / max) * g.plotH;
    drawGrid(s, g, 0, max, yOf, 3);
    const slot = g.plotW / ((s.data.close - s.data.open) / MINUTE);
    const width = Math.max(1, slot > 5 ? slot - 2 : slot * 0.7);
    ctx.fillStyle = s.colors.series[0];
    for (const b of bars) { ctx.fillRect(xOf(s, g, b.time) - width / 2, yOf(b.volume), width, M.top + g.plotH - yOf(b.volume)); }
}

function drawTimes(s, g) {
    const { ctx } = g, { open, close } = s.data, y = M.top + g.plotH;
    ctx.font = FONT;
    ctx.textBaseline = "top";
    ctx.textAlign = "center";
    ctx.fillStyle = s.colors.text;
    ctx.strokeStyle = s.colors.axis;
    ctx.lineWidth = 1;
    ctx.beginPath(); ctx.moveTo(M.left, y + 0.5); ctx.lineTo(M.left + g.plotW, y + 0.5); ctx.stroke();
    // Every half hour, or hours apart when that doesn't fit.
    const fits = Math.max(2, Math.floor(g.plotW / 70));
    const step = [30, 60, 120, 180].map(m => m * MINUTE).find(m => (close - open) / m <= fits) ?? close - open;
    for (let t = open; t <= close; t += step) {
        ctx.fillText(time(t), M.left + ((t - open) / (close - open)) * g.plotW, y + 6);
    }
}

function dot(ctx, x, y, fill, ring) {
    ctx.beginPath(); ctx.arc(x, y, 4, 0, 2 * Math.PI);
    ctx.fillStyle = fill; ctx.fill();
    ctx.lineWidth = 2; ctx.strokeStyle = ring; ctx.stroke();
}

function hide(s) {
    s.time = s.index = null;
    s.tooltip.hidden = true;
    drawOverlays(s);
}

// Moves the crosshair to the bar nearest a time.
function point(s, ms) {
    const bars = s.data.bars;
    s.time = ms;
    s.index = 0;
    bars.forEach((b, i) => { if (Math.abs(b.time - ms) < Math.abs(bars[s.index].time - ms)) { s.index = i; } });
    drawOverlays(s);
    showTooltip(s, bars[s.index]);
}

function drawOverlays(s) {
    for (const c of s.charts) {
        const g = c.g;
        if (!g) continue;
        const ctx = c.overlay.getContext("2d"), dpr = window.devicePixelRatio || 1;
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        ctx.clearRect(0, 0, g.width, g.height);
        const bar = s.index == null ? null : s.data.bars[s.index];
        if (!bar) continue;
        const x = xOf(s, g, bar.time);
        ctx.strokeStyle = s.colors.ink;
        ctx.globalAlpha = 0.5;
        ctx.lineWidth = 1;
        ctx.beginPath(); ctx.moveTo(x, M.top); ctx.lineTo(x, M.top + g.plotH); ctx.stroke();
        ctx.globalAlpha = 1;
        if (c.kind === "price") { dot(ctx, x, c.yOf(bar.close), s.colors.series[0], s.colors.surface); }
    }
}

function showTooltip(s, bar) {
    const t = s.tooltip;
    const add = (cls, ...children) => { const el = document.createElement("div"); el.className = cls; el.append(...children); return el; };
    const row = (value, label) => {
        const key = document.createElement("span"), v = document.createElement("strong"), l = document.createElement("span");
        key.className = "tt-key"; key.style.visibility = "hidden";
        v.textContent = value;
        l.className = "tt-label"; l.textContent = label;
        return add("tt-row", key, v, l);
    };
    if (s.data.portfolio) {
        const change = bar.close - s.data.bars[0].open;
        t.replaceChildren(add("tt-head", time(bar.time)), row(price(bar.close), "value"), row(`${change < 0 ? "−" : "+"}${price(Math.abs(change))}`, "since the open"));
    } else t.replaceChildren(add("tt-head", `${s.data.symbol} · ${time(bar.time)}`),
        row(price(bar.close), "close"), row(price(bar.open), "open"), row(price(bar.high), "high"), row(price(bar.low), "low"), row(bar.volume.toLocaleString(), "shares"));
    t.hidden = false;
    const left = s.pointer.x + 16;
    t.style.left = `${Math.max(0, left + t.offsetWidth > s.root.clientWidth ? s.pointer.x - t.offsetWidth - 16 : left)}px`;
    t.style.top = `${s.pointer.y + 12}px`;
}
