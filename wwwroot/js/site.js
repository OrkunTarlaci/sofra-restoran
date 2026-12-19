// Sofra: ortak istemci betiği.
// 1) Kısa bildirim (toast)
// 2) Canlı yenileme: SignalR'dan "guncelle" gelince data-canli="adres" alanları yeniden çekilir
// 3) data-hizli formlar: sayfa yenilenmeden gönderilir (mutfak ve salon düğmeleri)

window.Sofra = window.Sofra || {};

Sofra.toast = function (metin) {
    const kutu = document.getElementById('toast');
    if (!kutu) return;
    kutu.textContent = metin;
    kutu.classList.add('goster');
    clearTimeout(Sofra._toastZaman);
    Sofra._toastZaman = setTimeout(() => kutu.classList.remove('goster'), 3200);
};

Sofra.token = function () {
    const alan = document.querySelector('input[name="__RequestVerificationToken"]');
    return alan ? alan.value : '';
};

// ---------- Sesli uyarı ----------
// Tercih localStorage'da saklanır: ses bir kez açıldıysa açık kalır.
// Tarayıcılar her sayfa açılışında sesi, ekrana dokunulana kadar kilitler. Bu yüzden ses
// ekrandaki ilk dokunuşta (herhangi bir yere) sessizce açılır, kullanıcıdan bir şey istenmez.
// Yalnızca bir uyarı sesi kilit yüzünden çalamazsa şerit çıkar; dokununca kaçan ses çalınır.
Sofra.ses = {
    acik: localStorage.getItem('sofra-ses') === '1',
    ctx: null,
    kacan: null, // kilit yüzünden çalamayan son ses
    hazirla() {
        if (!this.acik) return;
        this.ctx = this.ctx || new (window.AudioContext || window.webkitAudioContext)();
        if (this.ctx.state === 'suspended') this.ctx.resume().then(() => this.kilitAcildi()).catch(() => { });
    },
    kilitAcildi() {
        if (this.ctx?.state !== 'running') return;
        const tur = this.kacan;
        this.kacan = null;
        this.seritGuncelle();
        if (tur) this.cal(tur);
    },
    ton(frekans, baslangic, sure, guc = .28, tur = 'sine') {
        const c = this.ctx, o = c.createOscillator(), g = c.createGain();
        o.type = tur;
        o.frequency.value = frekans;
        g.gain.setValueAtTime(.0001, c.currentTime + baslangic);
        g.gain.exponentialRampToValueAtTime(guc, c.currentTime + baslangic + .02);
        g.gain.exponentialRampToValueAtTime(.0001, c.currentTime + baslangic + sure);
        o.connect(g).connect(c.destination);
        o.start(c.currentTime + baslangic);
        o.stop(c.currentTime + baslangic + sure + .05);
    },
    cal(tur) {
        if (!this.acik) return;
        this.hazirla();
        if (!this.ctx) return;
        // Dokunuş olmadan gelen bir uyarıda tarayıcı sesi hâlâ kilitli tutuyorsa sesi sakla, şerit göster.
        if (this.ctx.state !== 'running' && !navigator.userActivation?.isActive) {
            this.kacan = tur;
            this.seritGuncelle();
            if (navigator.vibrate) navigator.vibrate(120);
            return;
        }
        if (tur === 'zil') {          // garson çağrısı: iki kez çalan masa zili
            [0, .55].forEach(t => { this.ton(1318, t, .5, .32, 'triangle'); this.ton(1568, t + .14, .5, .26, 'triangle'); });
        } else if (tur === 'hazir') { // tabak hazır: yükselen üç nota
            [[784, 0], [988, .14], [1175, .28]].forEach(([f, t]) => this.ton(f, t, .35));
        } else if (tur === 'yeni') {  // mutfağa yeni sipariş: gürültüde duyulsun diye iki kez çalan "ding-dong"
            [0, .9].forEach(t => {
                this.ton(1046, t, .55, .42, 'triangle'); this.ton(2093, t, .3, .12);
                this.ton(784, t + .28, .6, .42, 'triangle'); this.ton(1568, t + .28, .35, .1);
            });
        } else if (tur === 'hatirlat') { // bekleyen sipariş hatırlatması: tek, yumuşak zil
            this.ton(1046, 0, .45, .26, 'triangle'); this.ton(784, .24, .5, .26, 'triangle');
        } else {                      // yumuşak bilgi sesi
            this.ton(660, 0, .3, .18);
        }
        if (navigator.vibrate) navigator.vibrate(tur === 'zil' || tur === 'yeni' ? [180, 90, 180] : 120);
    },
    // Ses açık ve tarayıcı çalmaya izin veriyor mu?
    degistir() {
        this.acik = !this.acik;
        localStorage.setItem('sofra-ses', this.acik ? '1' : '0');
        if (this.acik) { this.hazirla(); this.cal('bilgi'); }
        this.dugmeleriGuncelle();
    },
    dugmeleriGuncelle() {
        document.querySelectorAll('[data-ses-dugme]').forEach(d => {
            d.textContent = this.acik ? 'Ses açık' : 'Sesli uyarıyı aç';
            d.classList.toggle('ses-acik', this.acik);
            d.setAttribute('aria-pressed', this.acik);
        });
        this.seritGuncelle();
    },
    // Ses düğmesi olan ekranlarda (mutfak, salon) ses kapalıysa ya da sayfa yenilendikten sonra
    // tarayıcı henüz izin vermediyse üstte büyük bir şerit çıkar; tek dokunuşla ses açılır.
    seritGuncelle() {
        if (!document.querySelector('[data-ses-dugme]')) return;
        let serit = document.getElementById('sesSeridi');
        const sorun = !this.acik ? 'kapali' : (this.kacan ? 'kacti' : null);
        if (!sorun) { serit?.remove(); return; }
        if (!serit) {
            serit = document.createElement('button');
            serit.type = 'button';
            serit.id = 'sesSeridi';
            serit.className = 'ses-seridi';
            serit.addEventListener('click', () => {
                if (!this.acik) this.degistir(); else this.hazirla();
                setTimeout(() => this.seritGuncelle(), 150);
            });
            document.querySelector('main')?.prepend(serit);
        }
        serit.textContent = sorun === 'kapali'
            ? 'Sesli uyarı kapalı. Yeni siparişte zil çalması için buraya dokunun.'
            : 'Yeni bir uyarı geldi ama tarayıcı sesi kısıtladı. Dinlemek için buraya dokunun.';
    }
};
document.addEventListener('click', (e) => {
    if (e.target.closest('[data-ses-dugme]')) Sofra.ses.degistir();
});
// Ekranın herhangi bir yerine ilk dokunuş, kaydırma tuşu ya da tuş basışı sesi sessizce açar.
['pointerdown', 'keydown', 'touchstart'].forEach(olay =>
    document.addEventListener(olay, (e) => {
        if (!e.target.closest?.('[data-ses-dugme]')) Sofra.ses.hazirla();
    }, { capture: true, passive: true }));
document.addEventListener('DOMContentLoaded', () => {
    Sofra.ses.dugmeleriGuncelle();
    // Tarayıcı bu siteye izin veriyorsa (sık kullanılan sitelerde Chrome verir) dokunuş beklemeden açılır.
    Sofra.ses.hazirla();
});

// Sunucudan gelen olaya göre hangi ekranda ne duyulacağı.
Sofra.uyar = function (grup, olay, no) {
    const masa = no ? `Masa ${no}` : 'Bir masa';
    if (grup === 'salon') {
        if (olay === 'cagri') { Sofra.ses.cal('zil'); Sofra.toast(`${masa} garson çağırıyor.`); }
        else if (olay === 'hesap-istendi') { Sofra.ses.cal('zil'); Sofra.toast(`${masa} hesabı istiyor.`); }
        else if (olay === 'hazir') { Sofra.ses.cal('hazir'); Sofra.toast(`${masa} siparişi hazır, mutfaktan alın.`); }
        else if (olay === 'misafir') { Sofra.ses.cal('bilgi'); Sofra.toast(`${masa} için misafir geldi.`); }
        else if (olay === 'yeni-siparis') { Sofra.ses.cal('bilgi'); }
    } else if (grup === 'mutfak') {
        if (olay === 'yeni-siparis') Sofra.ses.cal('yeni'); // mesaj ve vurgu Mutfak/Index sayfasında
    } else if (grup && grup.startsWith('masa-')) {
        if (olay === 'hazir') { Sofra.ses.cal('hazir'); Sofra.toast('Siparişiniz hazır, birazdan masanızda.'); }
        else if (olay === 'iptal') Sofra.toast('Bir siparişiniz mutfak tarafından iptal edildi.');
        else if (olay === 'hesap-kapandi') Sofra.toast('Hesabınız kapandı. Afiyet olsun, yine bekleriz!');
    }
};

Sofra.para = new Intl.NumberFormat('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
Sofra.tl = (t) => Sofra.para.format(t) + ' ₺';

(function () {
    const grup = document.body.dataset.grup;
    const alanlar = () => document.querySelectorAll('[data-canli]');

    async function yenile(olay) {
        for (const alan of alanlar()) {
            try {
                const yanit = await fetch(alan.dataset.canli, { headers: { 'X-Requested-With': 'fetch' }, cache: 'no-store' });
                if (yanit.ok) alan.innerHTML = await yanit.text();
            } catch { /* bağlantı yoksa bir sonraki denemede yenilenir */ }
        }
        document.dispatchEvent(new CustomEvent('sofra:yenilendi', { detail: olay }));
    }
    Sofra.yenile = yenile;

    // Sayfa yenilenmeden form gönderme
    document.addEventListener('submit', async (e) => {
        const form = e.target;
        if (!form.matches('form[data-hizli]')) return;
        e.preventDefault();
        if (form.dataset.onay && !confirm(form.dataset.onay)) return;
        const dugme = form.querySelector('button[type="submit"], button:not([type])');
        if (dugme) dugme.disabled = true;
        try {
            await fetch(form.action, { method: 'POST', body: new FormData(form), headers: { 'X-Requested-With': 'fetch' } });
            if (form.dataset.mesaj) Sofra.toast(form.dataset.mesaj);
            await yenile('form');
        } catch {
            Sofra.toast('Bağlantı hatası. Tekrar deneyin.');
            if (dugme) dugme.disabled = false;
        }
    });

    // Onay isteyen normal formlar
    document.addEventListener('submit', (e) => {
        const form = e.target;
        if (form.matches('form[data-onay]:not([data-hizli])') && !confirm(form.dataset.onay)) e.preventDefault();
    });

    if (!grup || !window.signalR) return;

    const gosterge = document.querySelector('[data-canli-gosterge]');
    const durum = (bagli) => {
        if (!gosterge) return;
        gosterge.classList.toggle('bagli', bagli);
        gosterge.textContent = bagli ? 'Canlı' : 'Bağlanıyor…';
    };

    const baglanti = new signalR.HubConnectionBuilder()
        .withUrl('/hub/siparis')
        .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
        .build();

    baglanti.on('guncelle', (olay, no) => { Sofra.uyar(grup, olay, no); yenile(olay); });
    baglanti.onreconnecting(() => durum(false));
    baglanti.onreconnected(async () => { durum(true); await baglanti.invoke('Katil', grup); yenile('yeniden-baglandi'); });
    baglanti.onclose(() => durum(false));

    async function baslat() {
        try {
            await baglanti.start();
            await baglanti.invoke('Katil', grup);
            durum(true);
        } catch {
            durum(false);
            setTimeout(baslat, 5000);
        }
    }
    baslat();

    // Bağlantı koparsa yedek olarak 10 saniyede bir yenile; geçen süreler de 30 sn'de bir güncellensin.
    setInterval(() => { if (baglanti.state !== 'Connected') yenile('yedek'); }, 10000);
    if (document.body.dataset.sureYenile) setInterval(() => yenile('sure'), 30000);
})();

// Üst barın gerçek yüksekliği: müşteri menüsündeki kategori şeridi tam altına yapışsın.
(function () {
    const ust = document.querySelector('.ust');
    if (!ust) return;
    const ayarla = () => document.documentElement.style.setProperty('--ust-yukseklik', ust.offsetHeight + 'px');
    ayarla();
    window.addEventListener('resize', ayarla);
})();

// ---------- Masa QR'ını tam ekran büyütme ----------
// [data-qr-buyut] işaretli küçük QR'a dokununca o masanın QR'ı ekranı kaplayacak kadar büyür;
// garson tableti misafire uzatır, misafir okutur. data-qr-baslik, data-qr-resim, data-qr-adres
// kutunun üzerinde durur.
(function () {
    let katman = null;
    const kacis = (m) => String(m ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    function ac(kutu) {
        if (katman) return;
        const baslik = kutu.dataset.qrBaslik || 'Masa QR kodu';
        const resim = kutu.dataset.qrResim || kutu.querySelector('img')?.src || '';
        const adres = kutu.dataset.qrAdres;
        katman = document.createElement('div');
        katman.className = 'qr-tam';
        katman.setAttribute('role', 'dialog');
        katman.setAttribute('aria-modal', 'true');
        katman.setAttribute('aria-label', `${baslik} QR kodu, tam ekran`);
        katman.innerHTML = `
            <div class="qr-tam-ic">
                <div class="qr-tam-marka">Sofra</div>
                <h2>${kacis(baslik)}</h2>
                <div class="qr-tam-resim"><img src="${kacis(resim)}" alt="${kacis(baslik)} QR kodu" /></div>
                <p class="qr-tam-sayac">Menü ve sipariş için telefonunuzun kamerasıyla okutun.</p>
                <div class="qr-tam-dugmeler">
                    <button type="button" class="dugme dugme-dev qr-tam-kapat">Kapat</button>
                    ${adres ? `<a class="dugme dugme-ikincil qr-tam-ac" href="${kacis(adres)}">Menüyü bu cihazda aç</a>` : ''}
                </div>
            </div>`;
        document.body.appendChild(katman);
        document.body.classList.add('qr-tam-acik');
        katman.querySelector('.qr-tam-kapat').focus();
        // Tarayıcı izin verirse gerçek tam ekran; vermezse katman yine bütün pencereyi kaplar.
        katman.requestFullscreen?.().catch(() => { });
    }

    function kapat() {
        if (!katman) return;
        if (document.fullscreenElement) document.exitFullscreen().catch(() => { });
        katman.remove();
        katman = null;
        document.body.classList.remove('qr-tam-acik');
    }

    // Küçük QR'ların köşesine büyütme işareti koy. Canlı yenileme QR'ı yeniden çizince işaret
    // silinir, bu yüzden her yenilemeden sonra tekrar eklenir.
    function isaretle() {
        document.querySelectorAll('[data-qr-buyut]').forEach(kutu => {
            if (kutu.tagName !== 'BUTTON') {
                kutu.setAttribute('role', 'button');
                kutu.setAttribute('tabindex', '0');
            }
            if (!kutu.hasAttribute('aria-label')) kutu.setAttribute('aria-label', `${kutu.dataset.qrBaslik || 'QR kodu'}: tam ekran büyüt`);
            kutu.title = 'Büyütmek için dokunun';
            if (kutu.hasAttribute('data-qr-isaretsiz') || kutu.querySelector('.qr-buyut-isaret')) return;
            const isaret = document.createElement('span');
            isaret.className = 'qr-buyut-isaret';
            isaret.setAttribute('aria-hidden', 'true');
            isaret.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M15 3h6v6M9 21H3v-6M21 3l-7 7M3 21l7-7"/></svg>';
            kutu.appendChild(isaret);
        });
    }
    isaretle();
    document.addEventListener('sofra:yenilendi', isaretle);

    document.addEventListener('click', (e) => {
        const kutu = e.target.closest('[data-qr-buyut]');
        if (kutu) ac(kutu);
    });
    document.addEventListener('keydown', (e) => {
        const kutu = document.activeElement;
        if ((e.key === 'Enter' || e.key === ' ') && kutu?.matches('[data-qr-buyut]') && kutu.tagName !== 'BUTTON') { e.preventDefault(); ac(kutu); }
    });

    // Kapat düğmesi, boş alana dokunma, Esc ya da tarayıcının tam ekrandan çıkması kapatır.
    document.addEventListener('click', (e) => {
        if (!katman) return;
        if (e.target.closest('.qr-tam-kapat') || e.target === katman) kapat();
    });
    document.addEventListener('keydown', (e) => { if (e.key === 'Escape') kapat(); });
    document.addEventListener('fullscreenchange', () => { if (!document.fullscreenElement) kapat(); });
})();

// ---------- Mutfak: bekleyen siparişi hatırlat ----------
// "Sırada" bekleyen ve henüz başlanmamış sipariş varsa dakikada bir hatırlatma zili çalar.
// Şef "Hazırlamaya başla"ya basınca hatırlatma kendiliğinden susar.
(function () {
    if (document.body.dataset.grup !== 'mutfak') return;
    setInterval(() => {
        if (document.querySelector('.bilet[data-durum="Yeni"]')) Sofra.ses.cal('hatirlat');
    }, 60000);
})();
