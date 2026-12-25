// Draws the Charts page: price, AlmaSMA with its fitted trend, the Legendre coefficients and the Fourier spectrum, on a
// shared date axis with one crosshair. Plain canvas, no library. Colours come from CSS custom properties (see app.css).

export const M = { left: 64, right: 72, top: 10, bottom: 26 };
const COEFFICIENT_NAMES = ["L0 level", "L1 tilt", "L2 bowl/hump", "L3 S-shape", "L4 W/M"];
const state = new WeakMap();

export function render(root, data, hiddenBands = []) {
    dispose(root);
    const charts = [...root.querySelectorAll("[data-chart]")].map(el => ({
        kind: el.dataset.chart,
        el,
        base: el.querySelector("canvas.base"),
        overlay: el.querySelector("canvas.overlay"),
    }));
    const tooltip = root.querySelector(".chart-tooltip");
    const s = { data, charts, tooltip, index: null, hiddenBands: new Set(hiddenBands) };
    const draw = () => { s.colors = readColors(root); charts.forEach(c => drawChart(s, c)); drawOverlays(s); };
    s.draw = draw;
    s.resize = new ResizeObserver(() => draw());
    charts.forEach(c => s.resize.observe(c.el));
    s.media = window.matchMedia("(prefers-color-scheme: dark)");
    s.onScheme = () => draw();
    s.media.addEventListener("change", s.onScheme);
    for (const c of charts) {
        c.onMove = e => pointer(s, c, e);
        c.onLeave = () => { s.index = null; s.strike = null; drawOverlays(s); tooltip.hidden = true; };
        c.overlay.addEventListener("pointermove", c.onMove);
        c.overlay.addEventListener("pointerleave", c.onLeave);
    }
    state.set(root, s);
    draw();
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

export function readColors(root) {
    const css = getComputedStyle(root);
    const v = name => css.getPropertyValue(name).trim();
    return {
        series: [1, 2, 3, 4, 5].map(i => v(`--series-${i}`)),
        seq: Array.from({ length: 13 }, (_, i) => v(`--seq-${100 + i * 50}`)),
        grid: v("--chart-grid"), axis: v("--chart-axis"), text: v("--chart-text-2"), ink: v("--chart-text-1"), surface: v("--chart-surface"),
    };
}

export function setup(canvas, el) {
    const dpr = window.devicePixelRatio || 1;
    const width = el.clientWidth, height = canvas.clientHeight;
    for (const c of [canvas, el.querySelector("canvas.overlay")]) {
        c.width = Math.round(width * dpr);
        c.height = Math.round(height * dpr);
    }
    const ctx = canvas.getContext("2d");
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.clearRect(0, 0, width, height);
    return { ctx, width, height, plotW: width - M.left - M.right, plotH: height - M.top - M.bottom };
}

const xOf = (s, g, i) => M.left + (s.data.dates.length <= 1 ? g.plotW / 2 : (i / (s.data.dates.length - 1)) * g.plotW);

function series(s, kind) {
    const d = s.data;
    switch (kind) {
        case "price": return [{ name: "Price", values: d.close, color: 0 }];
        case "alma": return [{ name: "AlmaSMA", values: d.almaSma, color: 0 }, { name: "Fitted trend", values: d.fitted, color: 1 }];
        case "coefficients": return d.coefficients.map((values, k) => ({ name: COEFFICIENT_NAMES[k], values, color: k }));
        case "options": return [{ name: "ATM call", values: d.atmCallSpreadPercent ?? [], color: 0 }, { name: "ATM put", values: d.atmPutSpreadPercent ?? [], color: 1 }];
        case "spectrum": return bands(s).filter(b => !s.hiddenBands.has(b.color));
        default: return [];
    }
}

function drawChart(s, c) {
    const g = setup(c.base, c.el);
    c.g = g;
    if (g.plotW <= 20 || s.data.dates.length === 0) return;
    if (c.kind === "strikes") { drawStrikes(s, c, g); return; }
    drawLines(s, c, g, series(s, c.kind));
    drawDates(s, g);
}

export function niceTicks(min, max, count = 5) {
    if (min === max) { min -= 1; max += 1; }
    const raw = (max - min) / count;
    const mag = Math.pow(10, Math.floor(Math.log10(raw)));
    const step = [1, 2, 2.5, 5, 10].map(m => m * mag).find(st => st >= raw) ?? 10 * mag;
    const ticks = [];
    for (let t = Math.ceil(min / step) * step; t <= max + step * 1e-9; t += step) ticks.push(+t.toFixed(10));
    return { ticks, step };
}

// Axis labels with as many decimals as the tick spacing needs.
export function tickLabel(v, step) {
    const decimals = Math.max(0, -Math.floor(Math.log10(step) + 1e-9));
    return Math.abs(v) < step / 1e6 ? "0" : v.toLocaleString(undefined, { minimumFractionDigits: decimals, maximumFractionDigits: decimals });
}

function format(v) {
    const a = Math.abs(v);
    return a >= 1000 ? v.toLocaleString(undefined, { maximumFractionDigits: 0 }) : a >= 10 ? v.toFixed(1) : a >= 1 ? v.toFixed(2) : v.toFixed(3);
}

function drawLines(s, c, g, list) {
    const { ctx } = g;
    const all = list.flatMap(l => l.values).filter(v => v != null);
    if (all.length === 0) return;
    let min = Math.min(...all), max = Math.max(...all);
    const magnitude = c.kind === "options" || c.kind === "spectrum";
    const signed = c.kind !== "price" && !magnitude;
    if (signed) { min = Math.min(min, 0); max = Math.max(max, 0); }
    // Spread % and cycle strength are magnitudes: start their axes at zero.
    if (magnitude) { min = 0; }
    const pad = (max - min) * 0.05 || 1;
    min -= pad; max += pad;
    const yOf = v => M.top + (1 - (v - min) / (max - min)) * g.plotH;
    c.yOf = yOf;
    // Grid and y labels: recessive.
    ctx.font = "11px system-ui, -apple-system, 'Segoe UI', sans-serif";
    ctx.textBaseline = "middle";
    ctx.textAlign = "right";
    const { ticks, step } = niceTicks(min, max);
    for (const t of ticks) {
        const y = Math.round(yOf(t)) + 0.5;
        ctx.strokeStyle = t === 0 && signed ? s.colors.axis : s.colors.grid;
        ctx.lineWidth = 1;
        ctx.beginPath(); ctx.moveTo(M.left, y); ctx.lineTo(M.left + g.plotW, y); ctx.stroke();
        ctx.fillStyle = s.colors.text;
        ctx.fillText(tickLabel(t, step) + (c.kind === "options" ? "%" : ""), M.left - 8, y);
    }
    // Lines: 2px, broken where values are missing.
    ctx.lineWidth = 2;
    ctx.lineJoin = "round";
    for (const l of list) {
        ctx.strokeStyle = s.colors.series[l.color];
        ctx.beginPath();
        let pen = false;
        l.values.forEach((v, i) => {
            if (v == null) { pen = false; return; }
            const x = xOf(s, g, i), y = yOf(v);
            pen ? ctx.lineTo(x, y) : ctx.moveTo(x, y);
            pen = true;
        });
        ctx.stroke();
    }
    // Sparse series (e.g. option spreads, one snapshot a day) also get 8px markers, so single days are visible.
    for (const l of list) {
        const points = l.values.filter(v => v != null).length;
        if (points === 0 || points > 60) continue;
        ctx.fillStyle = s.colors.series[l.color];
        l.values.forEach((v, i) => { if (v != null) { ctx.beginPath(); ctx.arc(xOf(s, g, i), yOf(v), 4, 0, 2 * Math.PI); ctx.fill(); } });
    }
    // Direct labels at the right end for up to two series (more get the legend only), in text ink.
    if (list.length <= 2 && list.length > 1) {
        ctx.textAlign = "left";
        const ends = list.map(l => {
            const i = l.values.findLastIndex(v => v != null);
            return i < 0 ? null : { name: l.name, y: yOf(l.values[i]) };
        }).filter(e => e).sort((a, b) => a.y - b.y);
        for (let i = 1; i < ends.length; i++) { if (ends[i].y - ends[i - 1].y < 13) ends[i].y = ends[i - 1].y + 13; }
        ctx.fillStyle = s.colors.ink;
        for (const e of ends) ctx.fillText(e.name, M.left + g.plotW + 8, Math.min(Math.max(e.y, M.top + 6), M.top + g.plotH));
    }
}

// The Fourier spectrum as five lines: the combined strength (root of the summed squared amplitudes) of each band of
// cycle lengths, per day. Bands follow the spectrum's own periods 120/k days.
const BANDS = [
    { name: "60–120 day cycles", min: 60, max: Infinity },
    { name: "30–59 day", min: 30, max: 60 },
    { name: "15–29 day", min: 15, max: 30 },
    { name: "8–14 day", min: 8, max: 15 },
    { name: "2–7 day", min: 0, max: 8 },
];
function bands(s) {
    const d = s.data;
    if (d._bands) return d._bands;
    d._bands = BANDS.map((b, k) => {
        const rows = d.periods.map((p, r) => (p >= b.min && p < b.max ? r : -1)).filter(r => r >= 0);
        const values = d.spectrum.map(col => (col ? Math.sqrt(rows.reduce((acc, r) => acc + col[r] * col[r], 0)) : null));
        return { name: b.name, values, color: k };
    });
    return d._bands;
}

function drawDates(s, g) {
    const { ctx } = g;
    const dates = s.data.dates, n = dates.length;
    const ticks = Math.max(2, Math.min(8, Math.floor(g.plotW / 110)));
    ctx.font = "11px system-ui, -apple-system, 'Segoe UI', sans-serif";
    ctx.textBaseline = "top";
    ctx.textAlign = "center";
    ctx.fillStyle = s.colors.text;
    const y = M.top + g.plotH;
    ctx.strokeStyle = s.colors.axis;
    ctx.lineWidth = 1;
    ctx.beginPath(); ctx.moveTo(M.left, y + 0.5); ctx.lineTo(M.left + g.plotW, y + 0.5); ctx.stroke();
    for (let t = 0; t < ticks; t++) {
        const i = Math.round((t / (ticks - 1)) * (n - 1));
        const label = new Date(dates[i] + "T00:00:00").toLocaleDateString(undefined, { month: "short", year: "numeric" });
        ctx.fillText(label, Math.min(Math.max(xOf(s, g, i), M.left + 24), M.left + g.plotW - 24), y + 6);
    }
}

function pointer(s, c, e) {
    const rect = c.overlay.getBoundingClientRect();
    const x = e.clientX - rect.left, y = e.clientY - rect.top;
    if (c.kind === "strikes") { strikePointer(s, c, x, e); return; }
    const g = c.g, n = s.data.dates.length;
    if (!g || x < M.left - 4 || x > M.left + g.plotW + 4 || n === 0) { c.onLeave(); return; }
    s.index = Math.min(n - 1, Math.max(0, Math.round(((x - M.left) / g.plotW) * (n - 1))));
    drawOverlays(s);
    showTooltip(s, e);
}

function drawOverlays(s) {
    for (const c of s.charts) {
        const g = c.g;
        if (!g) continue;
        const ctx = c.overlay.getContext("2d");
        const dpr = window.devicePixelRatio || 1;
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        ctx.clearRect(0, 0, g.width, g.height);
        if (c.kind === "strikes") { drawStrikeOverlay(s, c, ctx); continue; }
        if (s.index == null) continue;
        const x = Math.round(xOf(s, g, s.index)) + 0.5;
        ctx.strokeStyle = s.colors.ink;
        ctx.globalAlpha = 0.5;
        ctx.lineWidth = 1;
        ctx.beginPath(); ctx.moveTo(x, M.top); ctx.lineTo(x, M.top + g.plotH); ctx.stroke();
        ctx.globalAlpha = 1;
        if (c.yOf) {
            // Dots where the crosshair meets each line, ringed with the surface colour.
            for (const l of series(s, c.kind)) {
                const v = l.values[s.index];
                if (v == null) continue;
                ctx.beginPath(); ctx.arc(x, c.yOf(v), 4, 0, 2 * Math.PI);
                ctx.fillStyle = s.colors.series[l.color]; ctx.fill();
                ctx.lineWidth = 2; ctx.strokeStyle = s.colors.surface; ctx.stroke();
            }
        }
    }
}

function showTooltip(s, e) {
    const d = s.data, i = s.index, t = s.tooltip;
    t.replaceChildren();
    const head = document.createElement("div");
    head.className = "tt-head";
    head.textContent = new Date(d.dates[i] + "T00:00:00").toLocaleDateString(undefined, { weekday: "short", year: "numeric", month: "short", day: "numeric" });
    t.append(head);
    const row = (value, label, color) => {
        const r = document.createElement("div");
        r.className = "tt-row";
        const key = document.createElement("span");
        key.className = "tt-key";
        if (color) key.style.background = color; else key.style.visibility = "hidden";
        const v = document.createElement("strong");
        v.textContent = value;
        const l = document.createElement("span");
        l.className = "tt-label";
        l.textContent = label;
        r.append(key, v, l);
        t.append(r);
    };
    const fmt = v => v == null ? "–" : format(v);
    // Grouped by chart: each chart numbers its own series from colour 1, so the same colour appears once per group.
    const section = title => { const h = document.createElement("div"); h.className = "tt-section"; h.textContent = title; t.append(h); };
    row(fmt(d.close[i]), "price", null);
    section("AlmaSMA");
    row(fmt(d.almaSma[i]), "AlmaSMA", s.colors.series[0]);
    row(fmt(d.fitted[i]), "fitted trend", s.colors.series[1]);
    section("Coefficients");
    d.coefficients.forEach((values, k) => row(fmt(values[i]), COEFFICIENT_NAMES[k], s.colors.series[k]));
    row(d.rSquared[i] == null ? "–" : d.rSquared[i].toFixed(2), "R²", null);
    if (d.optionsCollected) {
        section("Option spreads");
        const pct = v => v == null ? "–" : `${v.toFixed(1)}%`;
        row(pct(d.atmCallSpreadPercent?.[i]), "ATM call spread", s.colors.series[0]);
        row(pct(d.atmPutSpreadPercent?.[i]), "ATM put spread", s.colors.series[1]);
    }
    section("Fourier");
    bands(s).filter(b => !s.hiddenBands.has(b.color)).forEach(b => row(fmt(b.values[i]), b.name, s.colors.series[b.color]));
    ["strongest", "2nd", "3rd"].forEach((rank, r) => {
        const period = d.cyclePeriods[r]?.[i];
        row(period == null ? "–" : `${format(period)}d`, period == null ? `${rank} cycle` : `${rank} cycle · size ${fmt(d.cycleAmplitudes[r][i])} · ${positionLabel(d.cyclePositions[r][i])}`, null);
    });
    t.hidden = false;
    const host = t.offsetParent.getBoundingClientRect();
    let left = e.clientX - host.left + 16, top = e.clientY - host.top + 12;
    if (left + t.offsetWidth > host.width) left = e.clientX - host.left - t.offsetWidth - 16;
    t.style.left = `${Math.max(0, left)}px`;
    t.style.top = `${top}px`;
}

// ---- Latest option snapshot: spread % by strike, on its own strike axis (not the shared date axis). ----

function strikeRows(s) { return s.data.latestOptions?.strikes ?? []; }

function drawStrikes(s, c, g) {
    const { ctx } = g;
    const snap = s.data.latestOptions, rows = strikeRows(s);
    if (!snap || rows.length === 0) return;
    const strikes = rows.map(r => r.strike);
    let xMin = Math.min(...strikes, snap.underlyingPrice), xMax = Math.max(...strikes, snap.underlyingPrice);
    const xPad = (xMax - xMin) * 0.04 || 1;
    xMin -= xPad; xMax += xPad;
    const values = rows.flatMap(r => [r.call?.spreadPercent, r.put?.spreadPercent]).filter(v => v != null);
    const yMax = (values.length ? Math.max(...values) : 1) * 1.08 || 1;
    const xOfStrike = k => M.left + ((k - xMin) / (xMax - xMin)) * g.plotW;
    const yOf = v => M.top + (1 - v / yMax) * g.plotH;
    c.xOfStrike = xOfStrike; c.yOf = yOf;
    ctx.font = "11px system-ui, -apple-system, 'Segoe UI', sans-serif";
    // Y grid: spread %.
    ctx.textBaseline = "middle"; ctx.textAlign = "right";
    const { ticks, step } = niceTicks(0, yMax);
    for (const t of ticks) {
        const y = Math.round(yOf(t)) + 0.5;
        ctx.strokeStyle = t === 0 ? s.colors.axis : s.colors.grid; ctx.lineWidth = 1;
        ctx.beginPath(); ctx.moveTo(M.left, y); ctx.lineTo(M.left + g.plotW, y); ctx.stroke();
        ctx.fillStyle = s.colors.text; ctx.fillText(`${tickLabel(t, step)}%`, M.left - 8, y);
    }
    // X axis: strikes.
    ctx.textBaseline = "top"; ctx.textAlign = "center"; ctx.fillStyle = s.colors.text;
    const every = Math.max(1, Math.ceil(rows.length / Math.max(2, Math.floor(g.plotW / 60))));
    rows.forEach((r, i) => { if (i % every === 0) ctx.fillText(strikeLabel(r.strike), xOfStrike(r.strike), M.top + g.plotH + 6); });
    // The stock price: a dashed hairline, labelled in text ink.
    const px = Math.round(xOfStrike(snap.underlyingPrice)) + 0.5;
    ctx.save(); ctx.setLineDash([4, 4]); ctx.strokeStyle = s.colors.axis; ctx.lineWidth = 1;
    ctx.beginPath(); ctx.moveTo(px, M.top); ctx.lineTo(px, M.top + g.plotH); ctx.stroke(); ctx.restore();
    ctx.fillStyle = s.colors.ink; ctx.textAlign = "left"; ctx.textBaseline = "top";
    ctx.fillText(`price ${format(snap.underlyingPrice)}`, Math.min(px + 4, M.left + g.plotW - 70), M.top);
    // Calls and puts: 2px lines with 8px markers, broken where a quote has no bid or ask.
    const lines = [{ name: "Calls", pick: r => r.call?.spreadPercent, color: 0 }, { name: "Puts", pick: r => r.put?.spreadPercent, color: 1 }];
    for (const l of lines) {
        ctx.strokeStyle = ctx.fillStyle = s.colors.series[l.color]; ctx.lineWidth = 2; ctx.lineJoin = "round";
        ctx.beginPath(); let pen = false;
        rows.forEach(r => { const v = l.pick(r); if (v == null) { pen = false; return; } const x = xOfStrike(r.strike), y = yOf(v); pen ? ctx.lineTo(x, y) : ctx.moveTo(x, y); pen = true; });
        ctx.stroke();
        rows.forEach(r => { const v = l.pick(r); if (v != null) { ctx.beginPath(); ctx.arc(xOfStrike(r.strike), yOf(v), 4, 0, 2 * Math.PI); ctx.fill(); } });
    }
    // Direct labels at the right end, in text ink.
    ctx.fillStyle = s.colors.ink; ctx.textAlign = "left"; ctx.textBaseline = "middle";
    const ends = lines.map(l => { const r = [...rows].reverse().find(r => l.pick(r) != null); return r ? { name: l.name, y: yOf(l.pick(r)) } : null; })
        .filter(e => e).sort((a, b) => a.y - b.y);
    for (let i = 1; i < ends.length; i++) { if (ends[i].y - ends[i - 1].y < 13) ends[i].y = ends[i - 1].y + 13; }
    for (const e of ends) ctx.fillText(e.name, M.left + g.plotW + 8, Math.min(Math.max(e.y, M.top + 6), M.top + g.plotH));
}

function strikePointer(s, c, x, e) {
    const rows = strikeRows(s);
    if (!c.xOfStrike || rows.length === 0 || x < M.left - 4 || x > M.left + c.g.plotW + 4) { c.onLeave(); return; }
    // Nearest strike to the pointer: the whole column is the hit target.
    let best = 0;
    rows.forEach((r, i) => { if (Math.abs(c.xOfStrike(r.strike) - x) < Math.abs(c.xOfStrike(rows[best].strike) - x)) best = i; });
    s.index = null; s.strike = best;
    drawOverlays(s);
    const t = s.tooltip, r = rows[best], snap = s.data.latestOptions;
    t.replaceChildren();
    const add = (cls, text) => { const el = document.createElement("div"); el.className = cls; el.textContent = text; t.append(el); return el; };
    add("tt-head", `Strike ${strikeLabel(r.strike)} · expires ${snap.expiration} (${snap.daysToExpiration} days)`);
    for (const [name, q, color] of [["Call", r.call, 0], ["Put", r.put, 1]]) {
        add("tt-section", name);
        const line = (value, label, key) => {
            const row = document.createElement("div"); row.className = "tt-row";
            const k = document.createElement("span"); k.className = "tt-key"; if (key) k.style.background = s.colors.series[color]; else k.style.visibility = "hidden";
            const v = document.createElement("strong"); v.textContent = value;
            const l = document.createElement("span"); l.className = "tt-label"; l.textContent = label;
            row.append(k, v, l); t.append(row);
        };
        if (!q) { line("–", "no quote", true); continue; }
        line(q.spreadPercent == null ? "–" : `${q.spreadPercent.toFixed(1)}%`, "spread of midpoint", true);
        line(`${q.bid.toFixed(2)} / ${q.ask.toFixed(2)}`, `bid / ask (spread ${q.spread.toFixed(2)})`, false);
        line(q.openInterest.toLocaleString(), `open interest · volume ${q.volume.toLocaleString()}`, false);
    }
    t.hidden = false;
    const host = t.offsetParent.getBoundingClientRect();
    let left = e.clientX - host.left + 16;
    if (left + t.offsetWidth > host.width) left = e.clientX - host.left - t.offsetWidth - 16;
    t.style.left = `${Math.max(0, left)}px`;
    t.style.top = `${e.clientY - host.top + 12}px`;
}

function drawStrikeOverlay(s, c, ctx) {
    const rows = strikeRows(s);
    if (s.strike == null || !c.xOfStrike || !rows[s.strike]) return;
    const r = rows[s.strike], x = Math.round(c.xOfStrike(r.strike)) + 0.5;
    ctx.strokeStyle = s.colors.ink; ctx.globalAlpha = 0.5; ctx.lineWidth = 1;
    ctx.beginPath(); ctx.moveTo(x, M.top); ctx.lineTo(x, M.top + c.g.plotH); ctx.stroke(); ctx.globalAlpha = 1;
    for (const [v, color] of [[r.call?.spreadPercent, 0], [r.put?.spreadPercent, 1]]) {
        if (v == null) continue;
        ctx.beginPath(); ctx.arc(x, c.yOf(v), 5, 0, 2 * Math.PI);
        ctx.fillStyle = s.colors.series[color]; ctx.fill();
        ctx.lineWidth = 2; ctx.strokeStyle = s.colors.surface; ctx.stroke();
    }
}

// Strikes as written on the option: 380, 42.5, 7.25.
function strikeLabel(k) { return Number.isInteger(k) ? `${k}` : k.toLocaleString(undefined, { maximumFractionDigits: 2 }); }

// Where a day falls in a cycle, from AlmaSmaAnalysis positions: 0 = peak, 0.25 = falling, 0.5 = trough, 0.75 = rising.
function positionLabel(p) {
    if (p == null) return "–";
    const phase = p < 0.125 || p >= 0.875 ? "near peak" : p < 0.375 ? "falling" : p < 0.625 ? "near trough" : "rising";
    return `${phase} (${p.toFixed(2)})`;
}

// Which charts the user hid on the Charts page, kept in this browser between visits.
const HIDDEN_KEY = "ngui.charts.hidden";
export function loadHidden() {
    try { const v = JSON.parse(localStorage.getItem(HIDDEN_KEY) ?? "[]"); return Array.isArray(v) ? v.filter(x => typeof x === "string") : []; }
    catch { return []; }
}
export function saveHidden(keys) {
    try { localStorage.setItem(HIDDEN_KEY, JSON.stringify(keys)); } catch { /* storage unavailable: the choice lasts for this visit only */ }
}

// Fourier bands (by index, 0 = 60–120 days … 4 = 2–7 days) the user hid; redraws with only the rest, colours unchanged.
export function setHiddenBands(root, bands) {
    const s = state.get(root);
    if (!s) return;
    s.hiddenBands = new Set(bands);
    s.draw();
}
const HIDDEN_BANDS_KEY = "ngui.charts.hiddenBands";
export function loadHiddenBands() {
    try { const v = JSON.parse(localStorage.getItem(HIDDEN_BANDS_KEY) ?? "[]"); return Array.isArray(v) ? v.filter(x => Number.isInteger(x)) : []; }
    catch { return []; }
}
export function saveHiddenBands(bands) {
    try { localStorage.setItem(HIDDEN_BANDS_KEY, JSON.stringify(bands)); } catch { /* storage unavailable: lasts for this visit only */ }
}
