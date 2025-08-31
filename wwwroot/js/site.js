// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
// =======================
// TripMate UI: scroll reveal
// =======================
document.addEventListener("DOMContentLoaded", function () {
    const cards = document.querySelectorAll(".card-hover");

    const revealOnScroll = () => {
        const triggerBottom = window.innerHeight * 0.9;
        cards.forEach(card => {
            const cardTop = card.getBoundingClientRect().top;
            if (cardTop < triggerBottom) card.classList.add("show");
        });
    };

    window.addEventListener("scroll", revealOnScroll);
    revealOnScroll();
});

// =======================
// TripMate Live Seat Updates (SignalR → /hubs/trips)
// =======================
if (typeof signalR !== "undefined") {
    document.addEventListener("DOMContentLoaded", async function () {
        const seatElements = document.querySelectorAll(".trip-seats");
        if (seatElements.length === 0) return;

        const seatsConn = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/trips")
            .withAutomaticReconnect()
            .build();

        seatsConn.on("SeatsUpdated", ({ tripId, availableSeats }) => {
            const seatSpan = document.querySelector(`#seats-${tripId}`);
            if (seatSpan) seatSpan.textContent = availableSeats;
        });

        try {
            await seatsConn.start();
            seatElements.forEach(el => {
                const tripId = parseInt(el.dataset.tripId, 10);
                seatsConn.invoke("JoinTripGroup", tripId).catch(console.error);
            });
            console.log("[TripMate] Seat updates connected.");
        } catch (err) {
            console.error("[TripMate] Seats SignalR failed:", err);
        }

        window.addEventListener("beforeunload", () => {
            seatElements.forEach(el => {
                const tripId = parseInt(el.dataset.tripId, 10);
                seatsConn.invoke("LeaveTripGroup", tripId).catch(() => { });
            });
        });
    });
}

// =======================
// Live Driver Location (SignalR → /hubs/location + Leaflet)
// =======================

// Keep a pending point if updates arrive before map is ready
window._pendingDriverPos = null;

// Helper the SignalR callback can call
window.updateDriverMarker = function (lat, lng, ts) {
    const statusEl = document.getElementById("map-status");
    if (!window.driverMap || !window.driverMarker) {
        window._pendingDriverPos = { lat, lng, ts };
        return;
    }
    window.driverMarker.setLatLng([lat, lng]);
    window.driverMap.setView([lat, lng], 13);
    if (statusEl) {
        const stamp = ts ? new Date(ts) : new Date();
        statusEl.textContent = "Последна локация: " + stamp.toLocaleTimeString();
    }
};

document.addEventListener("DOMContentLoaded", async function () {
    const mapElement = document.getElementById("driver-map");
    if (!mapElement || typeof signalR === "undefined" || typeof L === "undefined") return;

    const tripId = parseInt(mapElement.dataset.tripId, 10);
    const isDriver = mapElement.dataset.isDriver === "true";
    const statusEl = document.getElementById("map-status");

    // 1) Init map
    window.driverMap = L.map("driver-map").setView([42.6977, 23.3219], 6); // Bulgaria default
    L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", { maxZoom: 19 }).addTo(window.driverMap);
    window.driverMarker = L.marker([42.6977, 23.3219]).addTo(window.driverMap).bindPopup("Водачът е тук").openPopup();

    // Apply any pending point now that map is ready
    if (window._pendingDriverPos) {
        const { lat, lng, ts } = window._pendingDriverPos;
        window.updateDriverMarker(lat, lng, ts);
        window._pendingDriverPos = null;
    }

    // 2) Connect to DriverLocationHub
    const locConn = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/location")
        .withAutomaticReconnect()
        .build();

    // Receive live updates
    locConn.on("LocationUpdated", (p) => {
        if (p.tripId !== tripId) return;
        window.updateDriverMarker(p.lat, p.lng, p.ts);
    });

    try {
        await locConn.start();
        await locConn.invoke("JoinTripGroup", tripId);
        console.log("[TripMate] Location connected.");

        // Fetch last known location (if hub implements GetLastLocation)
        try {
            const last = await locConn.invoke("GetLastLocation", tripId);
            if (last && typeof last.lat === "number" && typeof last.lng === "number") {
                window.updateDriverMarker(last.lat, last.lng, last.ts);
            } else if (statusEl) {
                statusEl.textContent = "Изчакване на локация от водача…";
            }
        } catch {
            if (statusEl) statusEl.textContent = "Изчакване на локация от водача…";
        }

        // 3) If this user is the driver, stream geolocation via watchPosition (throttled)
        let lastSent = 0;
        let watchId = null;

        if (isDriver && "geolocation" in navigator) {
            if (statusEl) statusEl.textContent = "Споделяте локация с пътниците…";
            watchId = navigator.geolocation.watchPosition(
                pos => {
                    const now = Date.now();
                    if (now - lastSent < 5000) return; // throttle to 5s
                    lastSent = now;

                    const { latitude, longitude } = pos.coords;
                    window.updateDriverMarker(latitude, longitude, now); // immediate local UI
                    locConn.invoke("UpdateLocation", tripId, latitude, longitude).catch(() => { });
                },
                err => {
                    console.warn("Geolocation error:", err);
                    if (statusEl) statusEl.textContent = "Грешка при достъп до локация.";
                },
                { enableHighAccuracy: true, maximumAge: 5000, timeout: 10000 }
            );
        }

        // Cleanup
        window.addEventListener("beforeunload", () => {
            if (watchId !== null && navigator.geolocation && navigator.geolocation.clearWatch) {
                navigator.geolocation.clearWatch(watchId);
            }
            locConn.invoke("LeaveTripGroup", tripId).catch(() => { });
        });
    } catch (err) {
        console.error("[TripMate] Location SignalR failed:", err);
        if (statusEl) statusEl.textContent = "Неуспешна връзка за локация.";
    }
});

// =======================
// Global Notifications (SignalR → /hubs/notifications + Bootstrap toast)
// =======================
(function () {
    if (typeof signalR === "undefined") return;

    const toastContainer = document.getElementById("toast-container");
    const badge = document.getElementById("notif-count");

    function showToast(title, message, url) {
        if (!toastContainer) return;
        const wrapper = document.createElement("div");
        wrapper.className = "toast align-items-center text-bg-dark border-0";
        wrapper.setAttribute("role", "alert");
        wrapper.setAttribute("aria-live", "assertive");
        wrapper.setAttribute("aria-atomic", "true");
        wrapper.innerHTML = `
          <div class="d-flex">
            <div class="toast-body">
              <strong>${title}</strong><br/>${message}
            </div>
            <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
          </div>`;
        if (url) wrapper.addEventListener("click", () => (window.location = url));
        toastContainer.appendChild(wrapper);
        const t = new bootstrap.Toast(wrapper, { delay: 5000 });
        t.show();
    }

    async function startNotifications() {
        try {
            const notifConn = new signalR.HubConnectionBuilder()
                .withUrl("/hubs/notifications")
                .withAutomaticReconnect()
                .build();

            notifConn.on("Notify", payload => {
                showToast(payload.title ?? "TripMate", payload.message ?? "", payload.url ?? null);
                if (badge) {
                    const n = parseInt(badge.textContent || "0", 10) + 1;
                    badge.textContent = n;
                    badge.classList.remove("d-none");
                }
                if (payload && payload.chat && typeof window.openDirectChat === "function") {
                    const c = payload.chat;
                    window.openDirectChat(c.tripId, c.userId, c.userName, c.tripInfo);
                }
            });

            await notifConn.start();
            try {
                const res = await fetch("/Notifications/UnreadCount", { credentials: "same-origin" });
                const initial = await res.json();
                const badge = document.getElementById("notif-count");
                if (badge && initial > 0) {
                    badge.textContent = initial;
                    badge.classList.remove("d-none");
                }
            } catch { }

            console.log("[TripMate] Notifications connected.");
        } catch (e) {
            console.error("[TripMate] Notifications SignalR failed:", e);
        }
    }

    document.addEventListener("DOMContentLoaded", startNotifications);
})();

// ===== Direct chat bubble (SignalR /hubs/direct) =====
(function () {
    if (typeof signalR === "undefined") { console.warn("[TripMate] SignalR not loaded, chat disabled."); return; }

    const me = window.__TM_ME__ || "";
    const ui = {
        widget: document.getElementById("tm-chat"),
        body: document.getElementById("tm-chat-body"),
        input: document.getElementById("tm-chat-input"),
        send: document.getElementById("tm-chat-send"),
        headerName: document.getElementById("tm-chat-name"),
        headerTrip: document.getElementById("tm-chat-trip"),
        launcher: document.getElementById("tm-chat-launcher"),
        close: document.getElementById("tm-chat-close"),
        min: document.getElementById("tm-chat-min"),
    };

    let conn = null, joined = false, current = { tripId: null, peerId: null };

    function esc(s) { return (s || "").replace(/[&<>"']/g, m => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[m])); }
    function msgRow({ userId, text, at }) {
        const row = document.createElement("div"), mine = userId === me; row.className = "tm-msg-row " + (mine ? "tm-msg-me" : "");
        const b = document.createElement("div"); b.className = "tm-msg-bubble " + (mine ? "me" : "them");
        const when = new Date(at); b.innerHTML = esc(text) + `<div class="tm-msg-time">${when.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}</div>`;
        row.appendChild(b); return row;
    }
    function scrollBottom() { ui.body.scrollTop = ui.body.scrollHeight; }

    async function ensureConn() {
        if (conn) return;
        conn = new signalR.HubConnectionBuilder().withUrl("/hubs/direct").withAutomaticReconnect().build();
        conn.on("Receive", p => { ui.body.appendChild(msgRow(p)); scrollBottom(); });
        await conn.start();
    }
    async function joinIfNeeded() {
        if (joined && current.tripId == +ui.widget.dataset.trip && current.peerId == ui.widget.dataset.peer) return;
        if (joined) { try { await conn.invoke("Leave", current.tripId, current.peerId); } catch { } joined = false; }
        current.tripId = +ui.widget.dataset.trip; current.peerId = ui.widget.dataset.peer;
        await conn.invoke("Join", current.tripId, current.peerId); joined = true;

        ui.body.innerHTML = "";
        const items = await conn.invoke("Load", current.tripId, current.peerId, 50);
        items.forEach(m => ui.body.appendChild(msgRow({ userId: m.userId, text: m.text, at: m.at })));
        scrollBottom();
    }
    async function send() {
        const text = (ui.input.value || "").trim(); if (!text) return;
        try { await conn.invoke("Send", current.tripId, current.peerId, text); ui.input.value = ""; ui.input.focus(); }
        catch (e) { console.error("[TripMate] chat send failed:", e); }
    }

    // Public API 
    window.openDirectChat = async function (tripId, otherUserId, otherUserName, tripLabel) {
        try {
            await ensureConn();
            ui.headerName.textContent = otherUserId ? (otherUserName || "Потребител") : "Чат";
            ui.headerTrip.textContent = tripLabel || "";
            ui.widget.dataset.trip = tripId; ui.widget.dataset.peer = otherUserId; ui.widget.dataset.peername = otherUserName || "";
            await joinIfNeeded();
            ui.widget.style.display = "flex"; ui.launcher.style.display = "none"; ui.input.focus();
        } catch (e) {
            console.error("[TripMate] openDirectChat failed, fallback:", e);
            window.location = `/Messages/WithUser?tripId=${encodeURIComponent(tripId)}&receiverId=${encodeURIComponent(otherUserId)}`;
        }
    };

    if (ui.launcher) ui.launcher.addEventListener("click", () => { ui.widget.style.display = "flex"; ui.launcher.style.display = "none"; ui.input.focus(); });
    if (ui.min) ui.min.addEventListener("click", () => { ui.widget.style.display = "none"; ui.launcher.style.display = "inline-flex"; });
    if (ui.close) ui.close.addEventListener("click", async () => { try { if (conn && joined) await conn.invoke("Leave", current.tripId, current.peerId); } catch { } joined = false; ui.widget.style.display = "none"; ui.launcher.style.display = "none"; });
    if (ui.send) ui.send.addEventListener("click", send);
    if (ui.input) ui.input.addEventListener("keypress", e => { if (e.key === "Enter") { e.preventDefault(); send(); } });
})();
// Respect reduced motion
const prefersReduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

// 1) Scroll reveal
(() => {
    const els = document.querySelectorAll('.reveal');
    if (!els.length) return;
    const io = new IntersectionObserver((entries) => {
        entries.forEach(e => {
            if (e.isIntersecting) { e.target.classList.add('is-visible'); io.unobserve(e.target); }
        });
    }, { threshold: .15 });
    els.forEach(el => io.observe(el));
})();

// 2) Animated counters
(() => {
    const els = document.querySelectorAll('[data-count]');
    if (!els.length) return;

    const animate = (el) => {
        const end = Number(el.dataset.count || 0);
        const dur = prefersReduce ? 0 : 1200;
        const start = 0, t0 = performance.now();

        const step = (t) => {
            const p = Math.min(1, (t - t0) / dur);
            const eased = 1 - Math.pow(1 - p, 3);
            const val = Math.floor(start + (end - start) * (dur ? eased : 1));
            el.textContent = val.toLocaleString();
            if (p < 1) requestAnimationFrame(step);
        };
        requestAnimationFrame(step);
    };

    const io = new IntersectionObserver((entries) => {
        entries.forEach(e => { if (e.isIntersecting) { animate(e.target); io.unobserve(e.target); } });
    }, { threshold: .35 });
    els.forEach(el => io.observe(el));
})();

// 3) Typewriter headline
(() => {
    const el = document.querySelector('[data-typer]');
    if (!el) return;
    const words = (el.dataset.words || '').split('|').filter(Boolean);
    if (!words.length) return;

    let i = 0, j = 0, del = false;
    const tick = () => {
        const w = words[i];
        j += del ? -1 : 1;
        el.textContent = w.slice(0, j);
        if (!prefersReduce) {
            el.classList.add('tw');
            setTimeout(tick, del ? 40 : 70);
        } else {
            el.textContent = w;
        }
        if (j === w.length + 2) { del = true; }
        if (j <= 0) { del = false; i = (i + 1) % words.length; }
    };
    tick();
})();

// 4) Button ripple
document.addEventListener('click', (e) => {
    const btn = e.target.closest('.btn'); if (!btn) return;
    const r = document.createElement('span');
    r.className = 'ripple';
    const rect = btn.getBoundingClientRect();
    r.style.width = r.style.height = Math.max(rect.width, rect.height) + 'px';
    r.style.left = (e.clientX - rect.left - rect.width / 2) + 'px';
    r.style.top = (e.clientY - rect.top - rect.width / 2) + 'px';
    btn.appendChild(r);
    setTimeout(() => r.remove(), 610);
});
