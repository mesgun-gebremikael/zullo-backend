# ZULLO – bestående projektanteckningar

Uppdaterat 2026-11-26. Se också funktions- och lanseringsguiderna i docs/. Detta är sparade projektanteckningar, inte en schemalagd avisering.

## Uppskjutet av användaren
Resend/domän/SMTP skjuts upp uttryckligen. Påminn vid nästa arbete med registrering eller lanseringsförberedelser om: egen domän, Resend-konto, DNS-verifiering, API-nyckel som Render-hemlighet och verkligt inkorgstest. Ingen betaltjänst ska aktiveras. Guiden ligger i backend docs/RESEND_SETUP.md. Ny e-postregistrering är avsiktligt stängd med503 utan fungerande SMTP; befintlig login bevaras. Återinför aldrig obekräftade konton som genväg.

## Tidigare arbete
- Flutter-officiell lokalisering: 40 språk,544 kompletta UI-texter per språk, automatiskt/manuellt språkval, engelskt reservspråk och RTL. Modersmålsgranskning kvarstår.
- Profil-/chattgalleri, blockeringskort, modernare swipe/profil/navigation, religion och valfria samtalsfrågor. Upp till3 frågor med äldre svar bevarade. Hitta nya vänner.
- Automatisk GPS under användning/resume efter tillåtelse, ingen bakgrundsspårning; verklig radie-/åldersfallback med18+- och sekretessgränser.
- Verifierad mejlkod före nytt User/JWT, TLS-SMTP och begränsade försök/återförsök.
- Matchnotiskö, privat generisk meddelandepush och versionerad installationsägare vid kontobyten.
- Ett Premium med månad/år, separat Superlike/Boost-plånbok, verifierade serverrättigheter och kvittoskydd. Betalningar fortsatt avstängda. Okända avbrutna köp utan kvitto behöver auktoritativ återhämtning och butikstester före aktivering.
- GPS-kompatibilitetspatch och Java17-byggverktyg; varningar döljs inte.
- Senaste föregående kontroll:394 Fluttertester,311 servertester, ren Flutteranalys, PostgreSQL migration/konkurrens och servercontainer gröna. Slutlig Android/iOS-CI måste kontrolleras på rätt revision, tidigare resultat ska inte antas gälla nya ändringar.
- PR26 frontend (5aa569e) och PR22 backend (eb76ad8), ingen agentmerge eller produktion. Aktuell GitHubstatus behöver hämtas.

## Nytt uppdrag
Granska frontend och backend, förbättra konkret påvisade problem från A–Ö utan att förstöra befintligt. Fokus snabb mobilnavigation, lätta swipegester, snabba tydliga köpflöden och iOS/Android. Referensvideo: Instagram8.44sek,60fps, snabb flikväxling med bevarat innehåll och glidande markering. Emulatortest i debug kan inte bevisa fysisk telefons bildfrekvens.

## Tillstånd och lanseringsgränser
Tekniska beslut/fixar/tester och parallella agenter godkända. Ingen destruktiv databasändring, viktig dataradering, produktionspublicering eller betaltjänstaktivering utan separat godkännande. GPS, verkliga bilder/push, köp-/kvittosandbox, säker lagringsuppgradering, signering/APNs och språkgranskning måste verifieras före lansering.

## Dagens förbättringar av mobilflyt
Navigation behåller flikarnas innehåll och pausar dolda animationer; chattkvitton bygger inte om hemskärmen. Profil-/plånbokshämtningar samordnas och gamla kontosvar ignoreras. Swipe börjar animeras före nätverkssvar, förhindrar dubbeltryck och återställer vid fel/avbruten gest. Rewind, feed och swipe skyddas mot överlapp. Serverns feedfrågor har minskats från8 till3 och kvittohistorik hämtas i en batch med oförändrade ägar-/återbetalningsskydd. Köpknappen visar arbete direkt och kontot kontrolleras före butikens köpstart. Inga riktiga betalningar eller mejltjänster aktiverade. Se MOBILE_SMOOTHNESS_REVIEW.md (frontend) respektive MOBILE_PERFORMANCE_REVIEW.md (backend).

## Fortsatt återställningsarbete 2026-11-26
JWT-startskydd stoppar den offentliga utvecklingsnyckeln utanför Development och för korta nycklar innan servern startar. Ingen befintlig nyckel har bytts eller roterats. Se JWT_DEPLOYMENT_CONFIGURATION.md före driftsättning. En riktig pg_dump/pg_restore-kontroll med syntetiska data och helt separata PostgreSQL-resurser finns i DATABASE_RECOVERY.md. Kontrollen aktiverar inte leverantörens faktiska säkerhetskopiering och återställer aldrig riktiga kunddata. Mejl och betalningar fortsatt pausade/avstängda.

## Sju minuters granskning 2026-11-27: nya lösenord
Nyregistrering avvisar lösenord över72 UTF-8-byte innan hashning eller mejlutskick. BCrypt använder högst72 byte; den tidigare gränsen100 tecken kunde därför acceptera olika lösenord med samma effektiva prefix. Gränsen räknar byte även för svenska tecken och emoji. Befintlig inloggning och befintliga hashformat bevaras för kompatibilitet; inga konton eller nycklar ändras. HTTP400 använder strukturerade ValidationProblemDetails med errors.Password. Sex HTTP-regressionstester täcker exakt72 respektive över72 byte för ASCII, svenska och emoji. Klienten behöver fortfarande en tydlig lokaliserad förklaring av bytegränsen; visa inte den som72 tecken. Mejl/betalningar fortsatt pausade.

## Inställningsgranskning 27 november 2026
Alla synliga inställningskategorier har kartlagts i docs/SETTINGS_BACKEND_AUDIT.md. Sekretess-PATCH ändrar endast uttryckligen skickade fält och tillåter avstängning efter utgånget abonnemang. Paus kräver uttrycklig bool; rapport mot saknad användare ger404. 332 Release-tester passerade, inga överhoppade. Ingen migration, SMTP-aktivering, betalningsaktivering, merge eller produktion. Telefonprov och butikssandbox återstår.

## Kundspråk 28 november 2026
Pushinstallationer stöder validerat manuellt språk eller systemläge med färsk versionsordning. Systemläge använder OS-resursnycklar, manuellt läge generiska texter från de40 granskade ARB-katalogerna. Ägarbyte/utloggning/kontostängning rensar språkval; bakåtkompatibla klienter bevaras. Additiv nullable installationsspråkkolumn förberedd och testad i isolerad PostgreSQL, ej körd i produktion. Verifieringsmejl får40 mallar från samma kataloger och register/återsändning accepterar upplöst appspråk. SMTP är fortsatt pausat.352 Release-tester utan överhoppade eller kompilatorvarningar; riktig isolerad PostgreSQL-kontroll passerade. Se PUSH_LANGUAGE.md och VERIFICATION_EMAIL_LOCALIZATION.md. Ingen produktion/merge/betalning eller faktisk e-post/push aktiverad.

## Självständig lanseringsgranskning 5 december 2026
Abonnemangsarbetaren tog tidigare samma100 obekräftade konton vid upprepade providerfel och kunde svälta andra förnyelsekontroller. Nu roterar den genom begränsade batcher, återförsöker fel och behåller verifierad server/provider som enda rättighetskälla.353 fulla Release-tester godkända, inga överhoppade eller kompilatorvarningar. Regression med100 felande konton +friskt konto, återförsök och avstängd commerce passerade. Se SUBSCRIPTION_RECONCILIATION_REVIEW.md. Ingen migration, extern providerbegäran, aktivering, betaltjänst eller produktion.

## Fortsatt tillförlitlighetsgranskning 5 december 2026
Användaren vill fortsätta självständigt medan butikskonton väntar. Konto-/blockeringstoken, chattens token/identitet och återhämtning av kända kvitton kunde fastna före nätverkets tidsgräns. Separata lagringstidsgränser och saknade chatt-HTTP-tidsgränser införda; avslutade anrop kan inte senare starta HTTP efter tokenväntan. Återhämtning frigör samordnad begäran efter fastnad lagring/provider så nästa foreground kan försöka igen. Kvitton/spärrar raderas inte; inga automatiska meddelandeomskick eller köp införs, och samma klientmeddelande-ID bevaras vid uttryckligt återförsök. Standardtransport för blockering återanvänds.
Backend läste tidigare bildtjänstens svar med automatisk buffring före128KB-kontrollen; stora svar kunde redan vara inlästa och kontrollen kunde acceptera dem. Nu läses endast headers först och själva strömmen begränsas/avbryts under en gemensam tidsbudget; IO-fel får säker providerklassificering utan rådetaljer. Översizefelet reproducerat före rättningen.
536 fulla Fluttertester och358 fulla Release-servertester godkända, noll överhoppade backendtester/kompilatorvarningar, ren Flutteranalys. Se frontenddocs/RELIABILITY_REVIEW.md och backenddocs/PHOTO_PROVIDER_RESPONSE_REVIEW.md. Tidigare revisioner0128185/24d7778 har helt grön CI; senaste nya revisionernas byggkontroller bedöms separat.
Future-tidsgränser avbryter inte själva nativepluginen och bevisar inte att ett redan skickat nätverksanrop aldrig nådde servern. Fortsatt serveridempotens/kontoägarskap och telefon-/butikstester behövs. Ingen migration, extern providerbegäran, SMTP, avgift, konto, merge, kunddebitering eller produktion aktiverad.

## Chattcache och transaktionsavbrott 5 december 2026
Reproducerat cachefel rättat: ogiltigförklarad konversationshistorik ska också ta bort peerens pågående gamla hämtning ur samordningscachen. Gammalt svar kan inte ta bort en ny hämtning; andra peers påverkas inte. Frontenda9951c1,42 riktade tester samt546 fulla Fluttertester godkända, ren analys.
Backend RelationTransaction.Begin kunde lämna en påbörjad transaktion aktiv när ett PostgreSQL-lås misslyckades, och lyssnade inte på avbrott medan notifieringsarbetaren väntade på låsen. OptionalCancellationToken förs genom transaktion/shared-/parlås; ej överlämnad transaktion städas vid fel/avbrott, och dispatcher skickar sin befintliga token.359 fulla Release-tester godkända utan överhoppade/varningar. Riktig isolerad PostgreSQL-baselinefel reproducerad; rättning verifierad för kommando-timeout, lifecycle-/parlåsavbrott och återanvändning av kontext. Befintliga låsnycklar/ordning och bildfinalisering bevaras.
RefreshCoordinator granskad utan konstaterad ny defekt; misstänkt unread-eventläckage kunde inte reproduceras och befintligt generationsskydd behölls. Ingen schemaändring, providerbegäran, merge, kunddebitering, SMTP eller produktion. Senaste nya CI-resultat följs separat före klartbesked.
