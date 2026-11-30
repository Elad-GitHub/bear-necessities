# סקירת קוד — Bear Necessities (30.11.2026)

סקירה של כל הקוד: ‏7,900 שורות ב-backend בלי migrations, מתוכן כ-4,000 שורות בדיקות, ו-18,400 שורות ב-frontend.
כל ממצא מגיע עם מיקום ועם הצעה לתיקון. הממצאים מסודרים לפי חשיבות.

## מה כבר טוב
- **Clean Architecture:** הגבולות בין השכבות נשמרים. Domain לא תלוי בשום דבר, ו-Application מדבר עם התשתית רק דרך ממשקים (`IUnitOfWork`, `IStorageService`, `ITimeZoneLookup`).
- **Controllers:** דקים. כל endpoint בונה request ומעביר אותו ל-handler אחד.
- **ישויות:** value objects ל-IDs, factory methods ומתודות דומיין (`Place.SetTimezone`, `Approve`). אין setters ציבוריים.
- **הערות בקוד:** רובן מסבירות "למה" ולא "מה", כמו שה-CLAUDE.md מבקש.
- **בדיקות:** 317 ב-backend ו-31 ב-frontend. החלקים הרגישים מכוסים: מתכנן הטיול, שעות פתיחה, עריכות והרשאות.

---

## עדיפות 1 — לתקן לפני עלייה לאוויר

> **תוקן ב-30.11:**
> - **CORS:** יש עכשיו policy אחד לכל הסביבות. בפרודקשן הוא קורא את `Cors:AllowedOrigins`.
> - **שאילתות:** רצות אחת אחרי השנייה.
> - **מגבלות שדות:** הטופס קורא אותן מ-`listing-limits.ts`, ושם הן זהות לאלה של השרת.
> - **תמונות שלא אושרו:** מוצגות רק דרך קישור חתום לשעה, שנשלח לאדמין ולמי שהעלה אותן.
>
> נבדק בבדיקות וגם מול ה-API החי. הגדרת ה-CORS לפרודקשן לא נבדקה בסביבת Production אמיתית.

| # | ממצא | איפה | תיקון מוצע |
|---|---|---|---|
| 1 | **CORS מוגדר רק ב-Development.** בפרודקשן ה-frontend וה-API יישבו בכתובות שונות (`api.bearnecessities.app` ו-`bearnecessities.app`), והדפדפן יחסום כל קריאה. | `Program.cs:89-93, 181` | policy לפרודקשן עם רשימת origins מההגדרות (`Cors:AllowedOrigins`), ובלי `AllowAnyOrigin`. |
| 2 | **שאילתות EF מקבילות על אותו `DbContext`.** `Task.WhenAll` מריץ כמה שאילתות במקביל, ו-EF Core לא תומך בזה. כרגע זה עובד בגלל התזמון בלבד: בדקתי עם מקומות ואירועים שמורים יחד, ולא קרס. תחת עומס זה יזרוק "A second operation was started on this context". | `GetSavedItemsHandler.cs:47-58`, `GetConversationsHandler.cs:38-47` | `await` אחד אחרי השני. |
| 3 | **מגבלות שונות בין הטופס לשרת.** בשם: 100 תווים ב-frontend מול 200 בשרת. בתיאור: 2000 מול 4000. | `submit-listing.component.ts:249-250`, `CreatePlaceHandler`, `PlaceEdits` | מקור אחד למגבלות. ראו גם ממצא 12. |
| 4 | **תמונות שעוד לא אושרו נגישות לכל מי שיש לו את ה-id.** `GET /media/{id}/content` לא בודק את `ModerationStatus`. ה-ids הם GUID, אז הסיכון נמוך. תמונות שנדחו כבר נמחקות מ-R2. | `GetMediaContentHandler.cs` | להחזיר תמונה לא מאושרת רק למעלה ולאדמין, או להחזיר רק תמונות מאושרות ולהציג למנהלים תמונות ממתינות ב-URL חתום. |

## עדיפות 2 — מבנה ותחזוקה

### Frontend
| # | ממצא | הצעה |
|---|---|---|
| 5 | **`map.component.ts` הוא god component:** ‏1,527 שורות ו-72 מתודות. הוא אחראי על אתחול המפה, שכבות, אשכולות, פילטרים, density, מתכנן הטיול, תצוגת המסלול, נקודות מפגש, Happening now, טיסות ו-focus, מיקום, מקומות שמורים ופעימות. | לפצל לפי אחריות (SRP): `MapLayersService` לשכבות ולאשכולות, `TripPanelComponent` ו-`TripItineraryComponent` (בתוכם `TripSessionService` שכבר קיים), `MeetingPointService`, ו-`MapFiltersComponent` לפילטר "When?" ולצ'יפ "Show me". הקומפוננטה עצמה תתזמר בלבד, ותגיע לכ-300 שורות. |
| 6 | **שני סגנונות Angular באותו פרויקט:** ‏23 NgModules ואפס קומפוננטות standalone. ‏346 `*ngIf`/`*ngFor` מול 8 `@if`/`@for`. הזרקה בבנאי ב-37 קבצים מול `inject()` ב-7. | Angular 22 בנוי סביב standalone ו-control flow חדש. יש schematics אוטומטיים: `ng g @angular/core:control-flow`, `ng g @angular/core:standalone` ו-`ng g @angular/core:inject`. כדאי להריץ אותם בהדרגה, תיקייה אחרי תיקייה. |
| 7 | **קוד מת:** התיקייה `features/trip-planner` שלמה ולא מחוברת לשום route, כי המתכנן עבר לפאנל במפה. `MapService` מוזרק ולא בשימוש. `app-place-card` לא בשימוש באף מקום. | למחוק. כ-600 שורות. |
| 8 | **82 שימושים ב-`any`.** חלק נמצאים במקומות שיש להם DTO מוגדר, למשל `submit-listing` שקורא ל-`ApiService` ישירות עם `get<any>`. | להשתמש ב-`PlacesService` ובטיפוסים מ-`core/models`, ולהפעיל `noImplicitAny` ו-`@typescript-eslint/no-explicit-any`. |
| 9 | **85 קריאות `subscribe`, ורק 2 מהן עם `takeUntilDestroyed`.** קריאות HTTP מסתיימות לבד, אבל מנויים ל-route, לטיימרים ולאירועי מפה בקומפוננטות ארוכות חיים עלולים לדלוף. | `takeUntilDestroyed()` או `toSignal()` לכל מנוי שלא מסתיים לבד. |
| 10 | **כל קומפוננטה מגדירה פלטה משלה.** ‏14 קבצי SCSS מגדירים צבעים מקומיים (`$primary: #00796b;`, `$color-primary: #4db8a8;` ועוד), ואף אחד מהם לא מייבא את `styles/_variables.scss`. כך נוצרו גוונים שלא שייכים לפלטה, למשל הטורקיז הבהיר בדף המקום. בנוסף, קבצי SCSS ענקיים (עד 940 שורות) עם סגנונות כרטיס, כפתור וצ'יפ שחוזרים על עצמם. | `@use 'styles/variables'` בכל קומפוננטה, דרך `stylePreprocessorOptions.includePaths`, ו-partials משותפים ל-card, chip ו-section. דף המקום וה-theme של Material כבר תוקנו. |

### Backend
| # | ממצא | הצעה |
|---|---|---|
| 11 | **73 רישומי handlers ידניים** ב-`DependencyInjection.cs`. קל לשכוח רישום של handler חדש. | סריקת assembly אחת שרושמת כל מימוש של `IRequestHandler<,>`. |
| 12 | **ולידציה כפולה:** `CreatePlaceHandler.Validate` ו-`PlaceEdits.Validate` מחזיקים את אותם כללים עם מספרים קבועים (200, 4000, 100), וגם `CreateEventHandler`. | `PlaceRules` ו-`EventRules` בדפוס של `OpeningHoursRules`, עם קבועים שמגיעים מהישות (`Place.MaxNameLength`). |
| 13 | **`Program.cs` מערבב את ה-web host עם 5 פקודות CLI.** | `ConsoleCommands` כמחלקה נפרדת עם dispatcher, או פרויקט `BearNecessities.Tools`. |
| 14 | **פרויקט `BearNecessities.Shared` מחזיק קובץ אחד** (`StorageSettings`) ושתי תיקיות ריקות. | להעביר ל-Infrastructure ולמחוק את הפרויקט. |
| 15 | **אינדקסים "H3" מזויפים:** `H3IndexRes8` ו-`H3IndexRes5` שומרים מחרוזת `"h3_res8_{lat}_{lng}"` ולא תא H3 אמיתי. השם מטעה. | להחליט: H3 אמיתי (H3.net) לחיפוש גאוגרפי, או להסיר את השדות. השאילתות עובדות לפי lat/lng. |
| 16 | **פיצ'ר הודעות בלי ממשק:** ‏30 קבצים (Conversations, Messages) בלי שום קריאה מה-frontend. | להחליט: לבנות UI, להקפיא מחוץ ל-build, או למחוק. |

### תיעוד
| # | ממצא | הצעה |
|---|---|---|
| 17 | **ה-CLAUDE.md של ה-backend ישן:** כתוב בו "No test project exists yet", ש-Application "not yet implemented", ושה-EF configurations נמצאים ב-`Infrastructure/Configurations/`. בפועל הם ב-`Infrastructure/Persistence/Configurations/`. | לעדכן למצב הנוכחי. |
| 18 | **ה-CLAUDE.md של ה-frontend מתאר דברים שכבר לא קיימים:** `MapService`, ‏"Material Snackbar", ואתחול מפה ב-`ngOnInit`. | לעדכן, ולהוסיף את המוסכמות הנוכחיות: signals, `ApiService`, telemetry ו-offline. |

## עדיפות 3 — בדיקות
| # | ממצא | הצעה |
|---|---|---|
| 19 | **ב-frontend יש 9 קבצי spec מול כ-100 קבצי ts.** אין בדיקות לקומפוננטות הגדולות (map, submit-listing). | אחרי הפיצול בממצא 5: בדיקות ל-services החדשים. הן קלות לבדיקה כי הן לא תלויות ב-DOM. |
| 20 | **אין בדיקות אינטגרציה ל-API ולמאגרי הנתונים.** כל בדיקות ה-backend הן unit עם mocks. | `WebApplicationFactory` ו-SQL Server ב-Testcontainers לכמה זרימות קריטיות: הרשמה, יצירת מקום, אישור והצגה במפה. |

---

## סדר עבודה מומלץ
1. **ממצאים 1–4:** קטנים, וחלקם חוסמים עלייה לאוויר.
2. **ממצאים 7, 14, 17 ו-18:** ניקיון זול, וכל השאר נהיה קל יותר אחריו.
3. **ממצאים 11–13:** שינויים מכניים ב-backend עם סיכון נמוך, והבדיקות הקיימות שומרות עליהם.
4. **ממצא 6:** schematics אוטומטיים, תיקייה אחרי תיקייה, עם בדיקה אחרי כל אחת.
5. **ממצאים 5 ו-19:** פיצול המפה. זה השינוי הגדול ביותר, ולכן כדאי לעשות אותו אחרי שהקוד נקי.
6. **ממצאים 15, 16 ו-20:** החלטות מוצר ותשתית.
