# مطابقة قبول المرحلة الأولى — قرار عمل لا إعلان إغلاق

تاريخ المراجعة: 30 نوفمبر 2026. ملاحظة زمنية: تعرض المصادر الخارجية المقروءة
طوابع 28 نوفمبر؛ تُنقل أدناه كتواريخ سجل المصدر، لا كتغيير لتاريخ هذه الجلسة.

## التصحيح الحاسم من السجل الحي

أُعيدت قراءة خصائص المهام ومعايير القبول، لا الاعتماد على فقرات المستودع التاريخية:

- [P1-01](https://app.notion.com/p/41a13e9ed368816d9af7dcb5f0c7a149)
  و[P1-35](https://app.notion.com/p/42013e9ed368817aaa8fc736e7229b4d):
  **Done / Verified** بقبول المالك التشغيلي المسجّل «Owner acceptance 2026-11-28 —
  operational reference — residuals non-blocking». لا تعود حالة In Progress أو
  اشتراط اعتماد مهني لكل صف وصفًا حاليًا لهاتين المهمتين. القبول التشغيلي لا يثبت
  أن الوكيل نفّذ مراجعة قانونية مستقلة أو استورد البيانات.
- [P1-02](https://app.notion.com/p/41a13e9ed368817a8a0add0d3cd44fda):
  **Deferred / Not Started** بقرار المالك النهائي في 29 نوفمبر 2026؛ النطاق مستبعد
  من المنتج وخارطة الطريق واعتماديات Phase 1. لا استيراد أو migration أو تفعيل،
  ولا إعادة فتح للمهمة. أي ملفات/تقارير مرجعية موجودة تبقى خارج نطاق PROMO GEST.
- [P1-08](https://app.notion.com/p/41b13e9ed36881eea5a9cc4716b23c22):
  **Done / Verified**؛ قرار المالك: قراءة Permits عبر construction_or_documents،
  وCorrespondence/Other عبر documents_only. PR #318 مدمج؛ exact-main CI
  #46383048724 PASS 5/5 وCodeQL #46383048503 PASS 2/2.
- [P1-09](https://app.notion.com/p/41b13e9ed36881389c11d3952be5b837),
  [P1-12](https://app.notion.com/p/41b13e9ed3688198ae55d8179120b335),
  [P1-15](https://app.notion.com/p/41b13e9ed368813f94b9d9a17573f61a),
  [P1-17](https://app.notion.com/p/41b13e9ed36881049ac1f1c049e5d91c),
  [P1-19](https://app.notion.com/p/41b13e9ed36881b2b45bc929b51ae2bc):
  **Done / Verified** وفق سجلات الإغلاق والأدلة المحددة؛ لا تعاد إلى قائمة العمل
  بسبب ملاحظات Pending تاريخية أُغلقت لاحقاً.
- P1-06/P1-20/P1-49: **In Review / Pending**. P1-05 الخاص بإغلاق المرحلة
  ما زال **Blocked / Not Started**؛ لا يخلط مع P1-05 الخاص بميزانية المشروع، وهو Done/Verified.

### ملاحظة تاريخية عن مواد P1-02

الفقرات والأدوات والملفات التي تلت اعتماد المصدر الإداري في 28 نوفمبر ثم سبقت قرار
المالك النهائي في 29 نوفمبر تُحفظ كسجل تاريخي فقط. قرار المالك النهائي يسحب هذا
النطاق من PROMO GEST: لا استكمال لتصدير/تحزيم/استيراد أو seed أو migration أو API
أو تفعيل للمرجع الإداري ضمن المنتج. لا تُستخدم أي تبعية أو مخرجات من هذا المسار
لمنع Phase 1 أو فتح P1-02. لا نحذف الشيفرة أو المواد التاريخية في هذه المصالحة؛
ولا يعني بقاؤها في المستودع تفويضاً باستعمالها أو تطويرها.

## P1-06 — مطابقة المعايير التسعة

المسارات أدناه تبدأ من `apps/local-web/src` ما لم يُذكر غير ذلك.
«منفّذ/آلي» ليس مرادفًا لقبول شامل أو توقيع بشري.

| # | المعيار الحي باختصار | التنفيذ والدليل المحدد | المتبقي الفعلي |
|---|---|---|---|
| 1 | عقد ProjectWorkspaceView كامل وTS صارم | `app/App.tsx` يمرر المستخدم/المشروع/القسم وdirty/save/discard والتحقق من المشروع؛ فحوص TypeScript وFrontend ناجحة على رأس PR #320 وعلى `main @ 4743715fd946ba53f75c23d5a45b6fc621ddcc21` (CI `46406222995` PASS 5/5) | لا إعادة بناء workspace؛ يبقى القبول المرئي/البشري للمسارات المتأثرة منفصلاً |
| 2 | المسارات المحمية لا تركّب واجهات غير مخوّلة | حارس `canAccessRoute` قبل return في `AppContentRouter`. الاختبار المركّب `appContentRouter.test.ts` بالعربية/الفرنسية يرفض users/audit/diagnostics/parties دون تركيب محتوى محمي أو fetch، ويثبت mount لمسار audit المسموح ثم إزالة القارئ عند سحب الصلاحية وتجاهل النتيجة المتأخرة. أضاف PR #320 مصفوفة table-driven للمسارات الأربعة: users.manage وaudit.read وparties.directory.read، وفصل users.read عن manage وparties.identity.manage عن قراءة الدليل، وSYSTEM_ADMIN النشط/غير النشط والمستخدم المجهول. PR-head CI `46401207898` PASS 5/5 وCodeQL `46401207783` PASS 2/2؛ والتحقق المستقل على main موثق أدناه | غُطيت مصفوفة القدرات آلياً؛ لا ندّعي أن كل دور منتج خضع لمراجعة بصرية/يدوية في المتصفح. القبول RTL/LTR البشري منفصل |
| 3 | dirty صادق عبر Back/Forward/داخلي/مشروع/خروج/reload/close | `useUnsavedGuard` وApp؛ `navigation_dirty_settings.py` و`navigation_embedded.py` وhistory في `phase0.py`: Stay/Save في إعدادات المشروع، Back/Forward، تبديل المشروع، embedded C/D/E/K، وnative reload/tab-close. PR #319 يضيف Logout→Discard لكل محرر مضمن عند فشل نقل `POST /api/auth/logout`: retry/error ظاهر، الجلسة المشتركة باقية، snapshots لمجموعات API الأربع ثابتة، ولا business writes؛ ثم التنقل وإعادة فتح محرر نظيف بالقيمة المحفوظة. `phase0.py` يختبر أيضاً إزالة اعتراض logout ثم نجاح Retry (`204`) والتحقق من `/api/auth/me = 401` على أربعة profiles. الأدلة الآلية على main: CI `46406222995` PASS 5/5 وCodeQL `46406222949` PASS 2/2؛ [تفصيل الشريحة](P1-06-NAVIGATION-ACCEPTANCE.md) | لا يختبر PR #319 نجاح Retry داخل نفس محرر C/D/E/K بعد الفشل المحقون؛ نجاح Retry (204 ثم /auth/me=401) مثبت على App في `phase0.py` كمسار منفصل ضمن الملفات الأربعة. لا ندّعي حاصل ضرب كل الخيارات/الأفعال في سيناريو واحد؛ القبول البشري وRTL/LTR المرئي مستقلان؛ prompts أصلية لا Save وهمي |
| 4 | تنظيف الوصول المسحوب/cache/pinned/recent والعودة | `navigation_revocation.py`: سحب عضوية API حقيقي ثم بطاقة مخزنة مع sentinel يمنع إخفاء العيب بإعادة تحميل | لا ادعاء push invalidation قبل تحقق الخادم؛ قبول المؤسسة مستقل |
| 5 | API/CSRF/registry/routes/localization موحّدة | `core/api/apiClient.ts`، `app/routeRegistry.ts`، `core/modules/registry.ts`، `core/localization/translations.ts`؛ `frontendArchitecture.test.ts` | لا تنفيذ موازٍ في هذه الشريحة؛ تثبيت نتيجة CI النهائية |
| 6 | F–J planned بوضوح وإزالة no-op مع مراجعة قانونية | `createPlannedEndpointRejection` يرفض صراحةً بـ`501 MODULE_PLANNED`؛ `frontendArchitecture.test.ts` يستدعي Reporting وF/G/H/I/J ويتحقق من الرفض، ويفحص فصل workflow metadata عن `api/`. `moduleCatalog.test.ts` يثبت أن F–J حالات `PLANNED` ولكل sub-screen أعمدة وأفعال معطلة صريحة، ورفض أي معدلات ضريبية غير معتمدة. اختبار Frontend ضمن PR-head/main CI ناجح | المراجعة القانونية/الضريبية المؤهلة تظل مانع تفعيل مستقل؛ لا تعتبر وحدات F–J منفذة أو قابلة للاستخدام التشغيلي |
| 7 | إزالة أدوات الإصلاح العرضية | فحص Git tree الكامل عند `main @ 4743715fd946ba53f75c23d5a45b6fc621ddcc21` شمل 1,346 مساراً (`truncated=false`): لا توجد مسارات سكربت بأسماء repair/fix/hotfix؛ المطابقة الوحيدة هي ملف دليل `docs/evidence/p1-10-atomic-2026-11-27/repair-checks.json` وليس سكربتاً. يتسق ذلك مع baseline الذي يسجل إزالة أربعة Applet repair scripts | هذا جرد للملفات المتتبعة في هذا SHA، ولا يدّعي فحص ملفات غير متتبعة أو بيئات تشغيل خارج المستودع |
| 8 | npm/static-host/الفحوص/PR | PR #320 head `2773baf36b70d4114ee5926a291c51f76a7e8e84` اجتاز CI `46401207898` PASS 5/5 وCodeQL `46401207783` PASS 2/2. بعد الدمج، `main @ 4743715fd946ba53f75c23d5a45b6fc621ddcc21` اجتاز CI `46406222995` PASS 5/5 وCodeQL `46406222949` PASS 2/2؛ شملت الوظائف Documentation وFrontend و.NET 10/PostgreSQL 18 وWindows وProduction HTTPS evidence export | لا إغلاق لـP1-06 من نجاح CI وحده؛ تبقى حدود القبول اليدوي وبقية شروط المرحلة |
| 9 | وثائق صادقة وD-013 والمرحلة قيد الإنجاز | هذه المطابقة تسجل الدليل الفعلي على SHA النهائي، وتُبقي D-013 قرار تصميم لا قبولاً مؤسسياً؛ Phase 1 remains `IN_PROGRESS` وP1-05 closure stays Blocked | اعتماد نطاق الإصدار، الأدلة التشغيلية، والاعتمادات القانونية/المهنية لا يحلها CI أو تحديث الوثيقة |

## P1-20 — مطابقة المعايير الثمانية

| # | المعيار | الدليل / قرار العمل |
|---|---|---|
| 1 | مدخل تبديل واحد في الرأس للمؤسسة/المشروع/الهاتف | `app/ErpShellLayout.tsx`؛ assertions P1-20 في `tests/browser/phase0.py` تشمل المؤسسة والدليل والمشروع والهاتف |
| 2 | لا تبديل مكرر في identity/sidebar مع بقاء الهوية | `shared/components/ProjectIdentityStrip.tsx` وshell؛ اختبارات `projectNavigationChrome.test.ts` وassertions المتصفح |
| 3 | sidebar مصدر الأقسام دون tabs أفقية؛ routes/breadcrumbs محفوظة | shell وworkspace وrouteRegistry؛ اختبارات المصدر والمتصفح: tablist/tab صفر |
| 4 | pin/unpin والدليل وجهة مستقلة | App يحدّث React بعد الكتابة؛ المتصفح يتحقق من تغيير الزر فورًا، وإضافة المشروع المختار من الدليل إلى recent |
| 5 | لا تغيير API/عضوية/CSRF/dirty/revocation | لا تغييرات تشغيلية في هذه الشريحة؛ سيناريوهات navigation السابقة مستقلة ولا يُعاد تنفيذ المبدّل |
| 6 | regression لمدخل ومصدر أقسام واحد | `projectNavigationChrome.test.ts`؛ المتصفح يفحص العناصر الفعلية لا المصدر وحده |
| 7 | TS/tests/build/static-host وكل CI على رأس PR | نتائج التسليم السابقة مثبتة، والبوابة مطلوبة أيضًا للرأس الحالي |
| 8 | يدوي AR/FR desktop/mobile/keyboard/modal/dirty-switch | **غير مغلق**. نتائج آلية وتصحيح عيبي pin/recent لا تعيد تصنيف تقرير26 نوفمبر FAIL إلى PASS؛ تقرير منقول بلا أصول ليس قبولًا جديدًا |

## P1-49 — مطابقة المعايير العشرة

| # | المعيار | الدليل / قرار العمل |
|---|---|---|
| 1 | endpoint مستقل/page 1-based/max100 والحقول | `ProjectsController` وعقد `ProjectDirectoryPageDto` وخدمة ProjectService |
| 2 | CreatedAtUtc desc ثم Id | استعلام الدليل في `Infrastructure/Repositories/EfRepositories.cs`؛ اختبارات PG18 القائمة |
| 3 | actor نشط وadmin/عضو قبل Count/Skip/Take | خدمة/مستودع الدليل؛ `PostgresEndToEndTests.cs` يغطي مستخدمًا غير مسند، توسع العضوية وصفحتين وحدود scope |
| 4 | q/status في SQL قبل Count/pagination | استعلام EF مؤجل، ليس تحميل القائمة كاملة ثم تصفيتها |
| 5 | GET /api/projects القديم لا يتغير | endpoint القديم باقٍ للمبدّل؛ لا استبداله بعقد page |
| 6 | UI يستخدم directory فقط و25/50/100 وreset page | `ProjectsAccessView.tsx` و`projectDirectoryRequests.test.ts`؛ draft search منفصل عن applied search |
| 7 | refresh بعد mutation/عضوية بلا تسرب نطاق | request generations وactor scope وrefresh الموجود؛ lookup الموظفين مستقل، لا يمنع عرض مشاريع سليمة |
| 8 | AR/FR/loading/empty/error وأزرار وحدود واستجابة | حالات UI واختبارات المكوّن ثنائية اللغة؛ العرض البصري لا يثبت بـJSDOM |
| 9 | بلا migration/تغيير سياسة/مبدّل؛ regression وPG18/build/security | [تسليم الدليل وموثوقيته](P1-49-DIRECTORY-REQUEST-RELIABILITY.md)، PR293 ثم298 وفحوصهما؛ لا إعادة تنفيذ pagination |
| 10 | قبول يدوي بصري بعد طلب المالك، لا بديل CI | **غير مغلق**. طلب المراجعة المنقول مسجّل في [دفتر الإغلاق](PHASE-1-CLOSURE-EXECUTION.ar.md)؛ أصول القبول وربط المصدر غير متاحة هنا |

## النتيجة التنفيذية المحددة

1. دمج PR #321 عند main SHA `8e565c71b056655701f566fe0bc3618cc97f362c`
   حدّث أدلة P1-06 فقط؛ لا يغلق المهمة أو Phase 1.
2. لا نعيد تنفيذ P1-08 أو P1-12 أو P1-15 أو P1-17 أو P1-19؛ هذه المهام
   Done/Verified في سجل Execution Backlog، ولا يعاد فتحها دون regression موثق.
3. P1-01/P1-35 Done/Verified بقبول المالك؛ P1-02 Deferred نهائياً ولا يدخل
   في أي Dependency Test أو خطة تنفيذ. لا استيراد أو migration أو تفعيل.
4. P1-06/P1-11/P1-14/P1-20/P1-25/P1-36/P1-38/P1-49 تبقى ضمن حدود قبولها
   المستقلة؛ P1-05 إغلاق المرحلة Blocked. Phase 1 قيد الإنجاز ولا فتح Phase 2–5.
