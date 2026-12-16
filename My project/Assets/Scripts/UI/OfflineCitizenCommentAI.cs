using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generator komentar warga kontekstual 100% offline (tanpa API Key / internet).
/// Merakit komentar natural berbahasa Indonesia berdasarkan kondisi real-time game:
/// - Bencana aktif & sisa waktu timer (normal vs darurat/mepet)
/// - Cuaca dunia (Hujan / Berdebu / Cerah) & waktu (Siang / Sore / Senja)
/// - Trust warga, Delivery Streak, Respon Kilat, serta Promo harian Shop.
/// </summary>
public static class OfflineCitizenCommentAI
{
    private static readonly Queue<string> recentLines = new Queue<string>();
    private const int RecentMemorySize = 18;

    private static readonly string[] Citizens = {
        "Bu Sari", "Pak RT", "Kang Budi", "Teh Rina", "Pak Darto",
        "Mbak Nisa", "Mas Adi", "Bu Lurah", "Pak Hansip", "Teh Lina",
        "Kang Dedi", "Bu Wati", "Relawan Desa", "Dapur Umum"
    };

    private static readonly string[] UrgentOpeners = {
        "Waduh gawat!", "Tolong cepat Posko!", "Situasi makin kritis nih!",
        "Waktunya mepet banget!", "Darurat di sini!", "Segera meluncur ya Posko!"
    };

    private static readonly string[] RainTags = {
        "Hujannya makin deras,", "Jalanan licin kena hujan,", "Meski hujan deras,",
        "Air hujan terus turun,"
    };

    private static readonly string[] DuskTags = {
        "Sudah mulai gelap nih,", "Menjelang malam begini,", "Sebentar lagi posko tutup,"
    };

    private static readonly string[] BanjirCores = {
        "air sudah masuk ke teras rumah warga",
        "tanggul sungai mulai retak dan butuh ditahan",
        "genangan makin tinggi di jalan utama dusun",
        "warga butuh material tanggul darurat secepatnya",
        "beberapa rumah terendam dan perlu perbaikan cepat"
    };

    private static readonly string[] KeracunanCores = {
        "puskesmas desa mulai penuh warga yang mual",
        "stok obat di apotek umum sudah habis total",
        "banyak warga butuh penanganan medis segera",
        "asap racun bikin warga sesak dan pusing",
        "tim kesehatan desa menunggu kiriman obat darurat"
    };

    private static readonly string[] GempaCores = {
        "guncangan barusan bikin beberapa tembok retak",
        "warga berkumpul di lapangan karena takut gempa susulan",
        "ada rumah warga yang rusak kena getaran gempa",
        "debu puing bertebaran, warga butuh bantuan cepat"
    };

    private static readonly string[] LongsorCores = {
        "tanah dari bukit menutup sebagian akses jalan desa",
        "bebatuan longsor bikin warga kesulitan melintas",
        "lereng dekat permukiman longsor, butuh bantuan segera",
        "jalur distribusi agak tersendat timbunan tanah"
    };

    private static readonly string[] PlnCores = {
        "listrik padam total dan gardu sempat percikan api",
        "kabel konslet bikin satu dusun gelap gulita",
        "warga butuh tim darurat buat amankan panel listrik",
        "lampu rumah mati semua, tolong kirim bantuan SDM"
    };

    private static readonly string[] PanganCores = {
        "stok beras di dapur umum sudah menipis",
        "warga di posko pengungsian menunggu kiriman makanan",
        "logistik pangan hampir habis untuk sore ini",
        "ibu-ibu dapur umum butuh tambahan bahan pangan segera"
    };

    private static readonly string[] NeedSuffixes = {
        "mohon segera kirim {item} ya Posko!",
        "kami sangat butuh {item} sekarang!",
        "tolong prioritaskan kiriman {item}!",
        "semoga truk segera bawa {item} ke sini!"
    };

    private static readonly string[] SuccessOpeners = {
        "Alhamdulillah!", "Terima kasih banyak Posko!", "Mantap banget!",
        "Lega rasanya!", "Keren tim logistik!", "Warga senang sekali!"
    };

    private static readonly string[] SuccessBodies = {
        "Bantuannya pas banget dengan yang kami butuhkan",
        "Kiriman tiba tepat sasaran, semua warga terbantu",
        "Stok langsung kami bagikan ke warga yang terdampak",
        "Kerja cepat dan rapi, posko memang bisa diandalkan",
        "Barangnya lengkap dan langsung dipakai di lokasi"
    };

    private static readonly string[] QuickBodies = {
        "Cepat sekali sampainya, sebelum kondisi makin parah!",
        "Respon kilat! Belum sempat panik, truk sudah tiba!",
        "Gercep banget! Warga sampai kagum sama kecepatan Posko!"
    };

    private static readonly string[] FailOpeners = {
        "Aduh...", "Waduh Posko,", "Mohon maaf Posko,", "Sayang sekali,"
    };

    private static readonly string[] FailBodies = {
        "barang yang datang belum sesuai kebutuhan kami di sini.",
        "sepertinya muatannya tertukar, kami butuh jenis logistik lain.",
        "coba cek lagi Guidebook ya Posko agar bantuannya pas.",
        "warga masih menunggu barang yang tepat untuk bencana ini."
    };

    private static readonly string[] HighTrustChatter = {
        "Warga sudah siap bantu bongkar muat begitu truk tiba!",
        "Pelayanan Posko hari ini top banget, warga makin percaya!",
        "Banyak warga yang ikut mendoakan kelancaran tim Posko!",
        "Katanya ada donatur yang terkesan dengan kinerja Posko kita!"
    };

    private static readonly string[] LowTrustChatter = {
        "Warga mulai gelisah, ayo Posko kita kebut misi berikutnya!",
        "Kepercayaan warga sedang turun, pastikan barangnya tepat ya!",
        "Semoga pengiriman berikutnya tepat waktu supaya warga tenang."
    };

    private static readonly string[] CozyTips = {
        "Klik tanda seru (!) di peta untuk langsung kirim bantuan.",
        "Saat truk jalan, kamu tetap bisa geser peta & antrekan misi berikutnya!",
        "Cek Guidebook di kanan atas kalau ragu jenis barang tiap bencana.",
        "Kirim bantuan saat timer masih di atas 50% untuk bonus Respon Kilat!"
    };

    // Cameo spesial: Pak Prabowo (gaya tegas, bersemangat, & meme populer "oke gas / gemoy")
    private static readonly string[] PrabowoMissionLines = {
        "Oke gas! Segera kirim {item} ke lokasi, jangan sampai rakyat menunggu lama!",
        "Siap laksanakan! Pastikan {item} langsung meluncur ke desa terdampak!",
        "Semangat terus tim Posko! Rakyat butuh {item} sekarang, ayo gerak cepat!",
        "Ayo gas terus! Kondisi darurat begini, {item} harus tiba tepat waktu!"
    };

    private static readonly string[] PrabowoSuccessLines = {
        "Luar biasa! Oke gas, bantuannya sampai tepat sasaran, mantap sekali!",
        "Nah ini baru kerja cepat! Warga terbantu, saya apresiasi tim Posko!",
        "Gas terus! Pengiriman rapi, warga senang, suasananya langsung adem dan gemoy!",
        "Top sekali! Kalau kerjanya sigap begini, kepercayaan rakyat pasti meroket!"
    };

    private static readonly string[] PrabowoFailLines = {
        "Lho, jangan sampai keliru lagi ya! Cek panduannya dulu, ayo kita perbaiki!",
        "Tetap tenang, evaluasi cepat! Pastikan kiriman berikutnya pas untuk warga!"
    };

    private static readonly string[] PrabowoAmbientLines = {
        "Oke gas, semangat kerja hari ini! Jaga terus kepercayaan warga di peta!",
        "Mantap, posko kita makin kompak! Jangan lupa pantau stok logistik di Toko ya!",
        "Kalau responnya cepat dan tepat, warga senang dan pelayanannya makin gemoy!",
        "Ayo semangat tim logistik! Sedikit lagi target bantuan hari ini tuntas!"
    };

    public static string GenerateMissionComment(MissionData mission)
    {
        if (mission == null) return GenerateAmbientComment();

        string title = (mission.missionTitle ?? "").ToLowerInvariant();
        string item = string.IsNullOrEmpty(mission.correctItemName) ? "logistik" : mission.correctItemName;
        string itemText = mission.correctAmount > 0 ? $"{mission.correctAmount}x {item}" : item;

        // Peluang cameo komentar Pak Prabowo (~20%)
        if (Random.value < 0.20f)
        {
            string pLine = Pick(PrabowoMissionLines).Replace("{item}", itemText);
            return Deduplicate($"Pak Prabowo: \"{pLine}\"");
        }

        bool isUrgent = false;
        MissionTimer timer = Object.FindFirstObjectByType<MissionTimer>();
        if (timer != null && timer.TryGetMissionTime(mission, out float rem, out float tot, out bool running))
        {
            if (running && tot > 0f && (rem / tot) <= 0.35f)
                isUrgent = true;
        }

        string core;
        if (title.Contains("banjir")) core = Pick(BanjirCores);
        else if (title.Contains("racun") || item.ToLowerInvariant().Contains("kesehatan")) core = Pick(KeracunanCores);
        else if (title.Contains("gempa")) core = Pick(GempaCores);
        else if (title.Contains("longsor") || title.Contains("jembatan")) core = Pick(LongsorCores);
        else if (title.Contains("pln") || title.Contains("listrik") || title.Contains("korslet") || item.ToLowerInvariant().Contains("darurat")) core = Pick(PlnCores);
        else if (item.ToLowerInvariant().Contains("pangan")) core = Pick(PanganCores);
        else core = Pick(BanjirCores);

        string suffix = Pick(NeedSuffixes).Replace("{item}", itemText);
        string citizen = Pick(Citizens);

        string weatherPrefix = GetWeatherOrTimePrefix();
        string line;

        if (isUrgent)
        {
            line = $"{citizen}: \"{Pick(UrgentOpeners)} {Capitalize(core)}, {suffix}\"";
        }
        else if (!string.IsNullOrEmpty(weatherPrefix) && Random.value < 0.55f)
        {
            line = $"{citizen}: \"{weatherPrefix} {core}, {suffix}\"";
        }
        else
        {
            line = $"{citizen}: \"{Capitalize(core)}, {suffix}\"";
        }

        return Deduplicate(line);
    }

    public static string GenerateDeliveryReaction(bool isCorrect, bool isQuickResponse, int streak, string missionTitle)
    {
        // Peluang cameo reaksi Pak Prabowo (~22%)
        if (Random.value < 0.22f)
        {
            string pLine = isCorrect ? Pick(PrabowoSuccessLines) : Pick(PrabowoFailLines);
            return Deduplicate($"Pak Prabowo: \"{pLine}\"");
        }

        string citizen = Pick(Citizens);
        string line;

        if (isCorrect)
        {
            if (isQuickResponse)
            {
                line = $"{citizen}: \"{Pick(SuccessOpeners)} {Pick(QuickBodies)}\"";
            }
            else if (streak >= 2 && Random.value < 0.6f)
            {
                line = $"{citizen}: \"{Pick(SuccessOpeners)} Sudah {streak}x sukses beruntun, warga makin salut!\"";
            }
            else
            {
                string extra = !string.IsNullOrEmpty(missionTitle) && Random.value < 0.45f
                    ? $" untuk {missionTitle}."
                    : "!";
                line = $"{citizen}: \"{Pick(SuccessOpeners)} {Pick(SuccessBodies)}{extra}\"";
            }
        }
        else
        {
            line = $"{citizen}: \"{Pick(FailOpeners)} {Pick(FailBodies)}\"";
        }

        return Deduplicate(line);
    }

    public static string GenerateAmbientComment()
    {
        // Peluang cameo semangat dari Pak Prabowo (~20%)
        if (Random.value < 0.20f)
            return Deduplicate($"Pak Prabowo: \"{Pick(PrabowoAmbientLines)}\"");

        string citizen = Pick(Citizens);

        // 1. Cek Trust ekstrim
        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.currentTrust <= 30 && Random.value < 0.65f)
                return Deduplicate($"{citizen}: \"{Pick(LowTrustChatter)}\"");

            if (GameManager.Instance.currentTrust >= 80 && Random.value < 0.55f)
                return Deduplicate($"{citizen}: \"{Pick(HighTrustChatter)}\"");
        }

        // 2. Cek Promo Harian Shop
        if (PoskoUpgradeSystem.Instance != null && !string.IsNullOrEmpty(PoskoUpgradeSystem.Instance.dailyDiscountItem) && Random.value < 0.35f)
        {
            return Deduplicate($"{citizen}: \"Info nih Posko, hari ini {PoskoUpgradeSystem.Instance.dailyDiscountItem} lagi promo diskon 25% di Toko!\"");
        }

        // 3. Cek Cuaca Global
        if (WorldAtmosphereController.Instance != null)
        {
            if (WorldAtmosphereController.Instance.CurrentWeather == WorldAtmosphereController.WeatherState.Rain && Random.value < 0.55f)
                return Deduplicate($"{citizen}: \"Hujan lumayan deras hari ini, hati-hati di jalan ya tim truk!\"");

            if (WorldAtmosphereController.Instance.CurrentWeather == WorldAtmosphereController.WeatherState.Dusty && Random.value < 0.55f)
                return Deduplicate($"{citizen}: \"Angin berdebu dan jalanan rawan longsor, tetap waspada ya Posko!\"");
        }

        // 4. Cek Jam Senja
        if (TimeManager.Instance != null && TimeManager.Instance.isPM && TimeManager.Instance.currentHour >= 5 && Random.value < 0.5f)
        {
            return Deduplicate($"{citizen}: \"Sudah sore menjelang malam nih, semangat selesaikan misi hari ini!\"");
        }

        // 5. Fallback tips cozy
        return Deduplicate($"Info Posko: \"{Pick(CozyTips)}\"");
    }

    private static string GetWeatherOrTimePrefix()
    {
        if (WorldAtmosphereController.Instance != null &&
            WorldAtmosphereController.Instance.CurrentWeather == WorldAtmosphereController.WeatherState.Rain)
            return Pick(RainTags);

        if (TimeManager.Instance != null && TimeManager.Instance.isPM && TimeManager.Instance.currentHour >= 5)
            return Pick(DuskTags);

        return "";
    }

    private static string Pick(string[] pool)
    {
        return pool[Random.Range(0, pool.Length)];
    }

    private static string Capitalize(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return char.ToUpperInvariant(text[0]) + text.Substring(1);
    }

    private static string Deduplicate(string candidate)
    {
        // Catat ke memori agar variasi tetap segar
        if (recentLines.Contains(candidate))
            return candidate;

        recentLines.Enqueue(candidate);
        while (recentLines.Count > RecentMemorySize)
            recentLines.Dequeue();

        return candidate;
    }
}
