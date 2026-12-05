// Bu dosya UYGULAMA TARAFINDAN URETILIR (npm run api-tipleri); elle degistirmeyin.
export interface paths {
    "/api/v1/calisanlar": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        /** Calisan listesi (sifresini belirlemis mi dahil). */
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["CalisanDto"][];
                    };
                };
            };
        };
        put?: never;
        /** Calisan hesabi ac. */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["CalisanOlusturIstegi"];
                    "text/json": components["schemas"]["CalisanOlusturIstegi"];
                    "application/*+json": components["schemas"]["CalisanOlusturIstegi"];
                };
            };
            responses: {
                /** @description Created */
                201: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["CalisanDto"];
                    };
                };
                /** @description Conflict */
                409: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["ProblemDetails"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/calisanlar/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        /** Departman degistir / pasiflestir. Pasif ya da departmani degisen calisanin oturumlari kapanir. */
        put: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["CalisanGuncelleIstegi"];
                    "text/json": components["schemas"]["CalisanGuncelleIstegi"];
                    "application/*+json": components["schemas"]["CalisanGuncelleIstegi"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["CalisanDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/departmanlar": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        /** Departman listesi. sadeceAktif=false pasifleri de getirir (admin paneli). */
        get: {
            parameters: {
                query?: {
                    sadeceAktif?: boolean;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["DepartmanDto"][];
                    };
                };
            };
        };
        put?: never;
        /** Yeni departman. */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["DepartmanIstegi"];
                    "text/json": components["schemas"]["DepartmanIstegi"];
                    "application/*+json": components["schemas"]["DepartmanIstegi"];
                };
            };
            responses: {
                /** @description Created */
                201: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["DepartmanDto"];
                    };
                };
                /** @description Conflict */
                409: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["ProblemDetails"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/departmanlar/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        /** Departmani yeniden adlandir / pasiflestir / aktiflestir (silme yok: gecmis bozulmasin). */
        put: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["DepartmanIstegi"];
                    "text/json": components["schemas"]["DepartmanIstegi"];
                    "application/*+json": components["schemas"]["DepartmanIstegi"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["DepartmanDto"];
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/istatistikler": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["IstatistikDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/kimlik/kayit": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Vatandas kaydi. Hesap olsun olmasin ayni cevap; dogrulama baglantisi maile gider. */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["KayitIstegi"];
                    "text/json": components["schemas"]["KayitIstegi"];
                    "application/*+json": components["schemas"]["KayitIstegi"];
                };
            };
            responses: {
                /** @description No Content */
                204: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
                /** @description Bad Request */
                400: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["ProblemDetails"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/kimlik/eposta-dogrulama": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Maildeki baglantidaki kodla e-posta dogrulama. */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["EpostaDogrulaIstegi"];
                    "text/json": components["schemas"]["EpostaDogrulaIstegi"];
                    "application/*+json": components["schemas"]["EpostaDogrulaIstegi"];
                };
            };
            responses: {
                /** @description No Content */
                204: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/kimlik/dogrulama-maili": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Dogrulama mailini yeniden gonder (hesap yoksa ya da dogrulanmissa sessizce bir sey yapmaz). */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["EpostaIstegi"];
                    "text/json": components["schemas"]["EpostaIstegi"];
                    "application/*+json": components["schemas"]["EpostaIstegi"];
                };
            };
            responses: {
                /** @description No Content */
                204: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/kimlik/giris": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Giris. cerez=true (web): yenileme anahtari HttpOnly cereze yazilir, govdede donmez. */
        post: {
            parameters: {
                query?: {
                    cerez?: boolean;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["GirisIstegi"];
                    "text/json": components["schemas"]["GirisIstegi"];
                    "application/*+json": components["schemas"]["GirisIstegi"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["OturumDto"];
                    };
                };
                /** @description Unauthorized */
                401: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["ProblemDetails"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/kimlik/oturum-yenileme": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Oturum yenileme. Anahtar govdede (masaustu) ya da cerezde (web); her yenilemede anahtar degisir. */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["OturumYenileIstegi"];
                    "text/json": components["schemas"]["OturumYenileIstegi"];
                    "application/*+json": components["schemas"]["OturumYenileIstegi"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["OturumDto"];
                    };
                };
                /** @description Unauthorized */
                401: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["ProblemDetails"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/kimlik/cikis": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Cikis: yenileme anahtari iptal edilir (erisim anahtari en fazla 15 dk daha gecerli kalir). */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["OturumYenileIstegi"];
                    "text/json": components["schemas"]["OturumYenileIstegi"];
                    "application/*+json": components["schemas"]["OturumYenileIstegi"];
                };
            };
            responses: {
                /** @description No Content */
                204: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/kimlik/sifre-sifirlama": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Sifre sifirlama baglantisi iste (hesap olsun olmasin ayni cevap). */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["EpostaIstegi"];
                    "text/json": components["schemas"]["EpostaIstegi"];
                    "application/*+json": components["schemas"]["EpostaIstegi"];
                };
            };
            responses: {
                /** @description No Content */
                204: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/kimlik/sifre": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Maildeki baglantiyla yeni sifre (sifre sifirlama ve calisanin ilk sifresi). */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["SifreBelirleIstegi"];
                    "text/json": components["schemas"]["SifreBelirleIstegi"];
                    "application/*+json": components["schemas"]["SifreBelirleIstegi"];
                };
            };
            responses: {
                /** @description No Content */
                204: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/kimlik/ben": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        /** Giris yapmis kullanicinin bilgileri. */
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["KullaniciDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/kurumsal-dil-cevirileri": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Metni cevir. Yapay zeka calismiyorsa 503. */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["KurumsalDilIstegi"];
                    "text/json": components["schemas"]["KurumsalDilIstegi"];
                    "application/*+json": components["schemas"]["KurumsalDilIstegi"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["KurumsalCevapDto"];
                    };
                };
                /** @description Service Unavailable */
                503: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayet-analizleri": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /**
         * Metni analiz et: kisisel veriler maskelenir, duzeltilmis metin + oncelik + departman onerisi doner.
         * @description Hak bittiyse 429, yapay zeka calismiyorsa 503 (hak dusmez). Iki durumda da sikayet AI'siz gonderilebilir.
         */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["SikayetAnalizIstegi"];
                    "text/json": components["schemas"]["SikayetAnalizIstegi"];
                    "application/*+json": components["schemas"]["SikayetAnalizIstegi"];
                };
            };
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["AnalizSonucuDto"];
                    };
                };
                /** @description Too Many Requests */
                429: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["ProblemDetails"];
                    };
                };
                /** @description Service Unavailable */
                503: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayet-analizleri/kota": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        /** Kalan hak ve (hak bittiyse) yenilenme zamani. */
        get: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["KotaDurumuDto"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayetler": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        /** Sayfali liste (yeniden eskiye). Filtre: durum, departman. */
        get: {
            parameters: {
                query?: {
                    durum?: components["schemas"]["SikayetDurumu"];
                    departmanId?: string;
                    sayfa?: number;
                    sayfaBoyutu?: number;
                };
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["SayfaDtoOfSikayetOzetiDto"];
                    };
                };
            };
        };
        put?: never;
        /** Yeni sikayet. AnalizId verilirse onaylanan yapay zeka sonucu kullanilir; yoksa Yonlendirilmemis kuyruguna. */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path?: never;
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["SikayetOlusturIstegi"];
                    "text/json": components["schemas"]["SikayetOlusturIstegi"];
                    "application/*+json": components["schemas"]["SikayetOlusturIstegi"];
                };
            };
            responses: {
                /** @description Created */
                201: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["OlusturulanKayitDto"];
                    };
                };
                /** @description Bad Request */
                400: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["ProblemDetails"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayetler/{id}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        /** Sikayet detayi: mesajlar, ekler, hareket gecmisi. */
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["SikayetDetayDto"];
                    };
                };
                /** @description Not Found */
                404: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["ProblemDetails"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayetler/{id}/oto-cozum-cevabi": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Vatandasin otomatik cozume cevabi: Cozdu = kapanir, Cozmedi = departmana gider. */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["OtoCozumCevabiIstegi"];
                    "text/json": components["schemas"]["OtoCozumCevabiIstegi"];
                    "application/*+json": components["schemas"]["OtoCozumCevabiIstegi"];
                };
            };
            responses: {
                /** @description No Content */
                204: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayetler/{id}/mesajlar": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Bilet altina mesaj (vatandas ya da departman calisani). */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["MesajIstegi"];
                    "text/json": components["schemas"]["MesajIstegi"];
                    "application/*+json": components["schemas"]["MesajIstegi"];
                };
            };
            responses: {
                /** @description Created */
                201: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["MesajDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayetler/{id}/nihai-cozum": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Nihai cozum: bilet kapanir, vatandasa mail gider. */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["NihaiCozumIstegi"];
                    "text/json": components["schemas"]["NihaiCozumIstegi"];
                    "application/*+json": components["schemas"]["NihaiCozumIstegi"];
                };
            };
            responses: {
                /** @description No Content */
                204: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayetler/{id}/aktarim": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /** Calisan bileti sebep yazarak baska departmana aktarir (gecmiste gorunur). */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["AktarmaIstegi"];
                    "text/json": components["schemas"]["AktarmaIstegi"];
                    "application/*+json": components["schemas"]["AktarmaIstegi"];
                };
            };
            responses: {
                /** @description No Content */
                204: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayetler/{id}/departman": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        /** Admin bileti bir departmana atar (Yonlendirilmemis kuyrugu). */
        put: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody: {
                content: {
                    "application/json": components["schemas"]["DepartmanAtamaIstegi"];
                    "text/json": components["schemas"]["DepartmanAtamaIstegi"];
                    "application/*+json": components["schemas"]["DepartmanAtamaIstegi"];
                };
            };
            responses: {
                /** @description No Content */
                204: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
            };
        };
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayetler/{id}/ekler": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        get?: never;
        put?: never;
        /**
         * Ek yukle (multipart, alan adi "dosya"): JPEG/PNG/WebP/PDF, en cok 5 MB, sikayet basina 3.
         * @description Tur dosya adindan degil iceriginden (dosya imzasi) anlasilir.
         */
        post: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                };
                cookie?: never;
            };
            requestBody: {
                content: {
                    "multipart/form-data": {
                        dosya?: components["schemas"]["IFormFile"];
                    };
                };
            };
            responses: {
                /** @description Created */
                201: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["EkDto"];
                    };
                };
            };
        };
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
    "/api/v1/sikayetler/{id}/ekler/{ekId}": {
        parameters: {
            query?: never;
            header?: never;
            path?: never;
            cookie?: never;
        };
        /** Eki indir (her zaman indirme olarak; tarayicida sayfa gibi acilmaz). */
        get: {
            parameters: {
                query?: never;
                header?: never;
                path: {
                    id: string;
                    ekId: string;
                };
                cookie?: never;
            };
            requestBody?: never;
            responses: {
                /** @description OK */
                200: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": unknown;
                    };
                };
                /** @description Not Found */
                404: {
                    headers: {
                        [name: string]: unknown;
                    };
                    content: {
                        "application/json": components["schemas"]["ProblemDetails"];
                    };
                };
            };
        };
        put?: never;
        post?: never;
        delete?: never;
        options?: never;
        head?: never;
        patch?: never;
        trace?: never;
    };
}
export type webhooks = Record<string, never>;
export interface components {
    schemas: {
        AktarmaIstegi: {
            /** Format: uuid */
            yeniDepartmanId: string;
            sebep: string;
        };
        AnalizSonucuDto: {
            /** Format: uuid */
            analizId: string;
            duzeltilmisMetin: string;
            oncelik: string;
            onerilenDepartmanAdi: null | string;
            otoCozum: null | string;
            /** Format: int32 */
            kalanHak: number;
        };
        CalisanDto: {
            /** Format: uuid */
            id: string;
            adSoyad: string;
            eposta: string;
            /** Format: uuid */
            departmanId: null | string;
            departmanAdi: null | string;
            aktif: boolean;
            sifreBelirlendi: boolean;
        };
        CalisanGuncelleIstegi: {
            /** Format: uuid */
            departmanId: string;
            aktif: boolean;
        };
        CalisanOlusturIstegi: {
            adSoyad: string;
            eposta: string;
            /** Format: uuid */
            departmanId: string;
        };
        DepartmanAtamaIstegi: {
            /** Format: uuid */
            departmanId: string;
        };
        DepartmanDto: {
            /** Format: uuid */
            id: string;
            ad: string;
            aktif: boolean;
        };
        DepartmanIstatistigiDto: {
            /** Format: uuid */
            departmanId: null | string;
            departmanAdi: string;
            /** Format: int32 */
            acik: number;
            /** Format: int32 */
            cozulen: number;
            /** Format: double */
            ortalamaCozumSaati: null | number;
        };
        DepartmanIstegi: {
            ad: string;
            /** @default true */
            aktif: boolean;
        };
        EkDto: {
            /** Format: uuid */
            id: string;
            dosyaAdi: string;
            icerikTuru: string;
            /** Format: int64 */
            boyut: number;
        };
        EpostaDogrulaIstegi: {
            /** Format: uuid */
            kullaniciId: string;
            kod: string;
        };
        EpostaIstegi: {
            eposta: string;
        };
        GirisIstegi: {
            eposta: string;
            sifre: string;
        };
        HareketDto: {
            tur: string;
            /** Format: uuid */
            kullaniciId: null | string;
            /** Format: uuid */
            eskiDepartmanId: null | string;
            /** Format: uuid */
            yeniDepartmanId: null | string;
            aciklama: null | string;
            /** Format: date-time */
            zaman: string;
        };
        /** Format: binary */
        IFormFile: string;
        IstatistikDto: {
            /** Format: int32 */
            toplamSikayet: number;
            /** Format: int32 */
            toplamCozulen: number;
            /** Format: int32 */
            yonlendirilmemis: number;
            /** Format: int32 */
            otoCozumBekleyen: number;
            /** Format: int32 */
            otoCozumleKapanan: number;
            /** Format: double */
            otoCozumOrani: number;
            departmanlar: components["schemas"]["DepartmanIstatistigiDto"][];
        };
        KayitIstegi: {
            adSoyad: string;
            eposta: string;
            sifre: string;
        };
        KotaDurumuDto: {
            /** Format: int32 */
            kalanHak: number;
            /** Format: date-time */
            yenilenmeZamani: null | string;
        };
        KullaniciDto: {
            /** Format: uuid */
            id: string;
            adSoyad: string;
            eposta: string;
            rol: string;
            /** Format: uuid */
            departmanId: null | string;
            departmanAdi: null | string;
        };
        KurumsalCevapDto: {
            metin: string;
        };
        KurumsalDilIstegi: {
            metin: string;
        };
        MesajDto: {
            /** Format: uuid */
            id: string;
            /** Format: uuid */
            gonderenId: string;
            vatandastanMi: boolean;
            metin: string;
            nihaiCozumMu: boolean;
            /** Format: date-time */
            zaman: string;
        };
        MesajIstegi: {
            metin: string;
        };
        NihaiCozumIstegi: {
            metin: string;
        };
        OlusturulanKayitDto: {
            /** Format: uuid */
            id: string;
        };
        OtoCozumCevabiIstegi: {
            cozdu: boolean;
        };
        OturumDto: {
            erisimAnahtari: string;
            /** Format: date-time */
            erisimBitisi: string;
            yenilemeAnahtari: null | string;
            /** Format: date-time */
            yenilemeBitisi: string;
            kullanici: components["schemas"]["KullaniciDto"];
        };
        OturumYenileIstegi: {
            yenilemeAnahtari: null | string;
        };
        ProblemDetails: {
            type?: null | string;
            title?: null | string;
            /** Format: int32 */
            status?: null | number;
            detail?: null | string;
            instance?: null | string;
        };
        SayfaDtoOfSikayetOzetiDto: {
            ogeler: components["schemas"]["SikayetOzetiDto"][];
            /** Format: int32 */
            sayfa: number;
            /** Format: int32 */
            sayfaBoyutu: number;
            /** Format: int32 */
            toplam: number;
        };
        SifreBelirleIstegi: {
            /** Format: uuid */
            kullaniciId: string;
            kod: string;
            yeniSifre: string;
        };
        SikayetAnalizIstegi: {
            metin: string;
        };
        SikayetDetayDto: {
            /** Format: uuid */
            id: string;
            /** Format: uuid */
            vatandasId: string;
            baslik: string;
            metin: string;
            orijinalMetin: string;
            durum: string;
            oncelik: string;
            duygu: null | string;
            /** Format: uuid */
            departmanId: null | string;
            departmanAdi: null | string;
            otoCozumMetni: null | string;
            yapayZekaKullanildi: boolean;
            cozumSekli: null | string;
            /** Format: date-time */
            olusturmaZamani: string;
            /** Format: date-time */
            cozumZamani: null | string;
            mesajlar: components["schemas"]["MesajDto"][];
            ekler: components["schemas"]["EkDto"][];
            hareketler: components["schemas"]["HareketDto"][];
        };
        SikayetDurumu: number;
        SikayetOlusturIstegi: {
            baslik: string;
            metin: string;
            /** Format: uuid */
            analizId: null | string;
        };
        SikayetOzetiDto: {
            /** Format: uuid */
            id: string;
            baslik: string;
            durum: string;
            oncelik: string;
            /** Format: uuid */
            departmanId: null | string;
            departmanAdi: null | string;
            /** Format: date-time */
            olusturmaZamani: string;
            /** Format: date-time */
            cozumZamani: null | string;
        };
    };
    responses: never;
    parameters: never;
    requestBodies: never;
    headers: never;
    pathItems: never;
}
export type $defs = Record<string, never>;
export type operations = Record<string, never>;
