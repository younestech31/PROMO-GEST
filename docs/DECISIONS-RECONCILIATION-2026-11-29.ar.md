# تسوية القرارات المنتظرة — P1-08 وP1-05 (إغلاق المرحلة)

**التاريخ:** 29 نوفمبر 2026
**الفرع:** `arena/10c99fe2-promo-gest` (الفرع الحالي، نشط)
**المرجع:** [سجل تنفيذ إغلاق المرحلة](PHASE-1-CLOSURE-EXECUTION.ar.md) — جدول «ما يمكن إنجازه هنا / ما يظل مطلوبًا للإغلاق»؛ [مطابقة المسار](ROADMAP-RECONCILIATION-2026-11-27.ar.md).
**الحدود:** هذه تسوية قرارات وتوثيق فقط. لا تغيير في وقت التشغيل، ولا تغيير في السياسات الأمنية، ولا منح، ولا ترحيل، ولا بيانات تشغيلية، ولا نشر. لا تُختلق موافقات مؤسسية أو قانونية.

---

## P1-08 — سياسة الفئات (حفظ العقد الحالي)

### القرار المُنجز هنا (ما يمكن إنجازه دون قرار مالك)

تم تنفيذ وتوثيق الجزء القابل للإنجاز من القرار: **حفظ العقد الحالي، وعدم توسيع القراءة، وإبقاء KYC/المالي منفصلين**.

**1. حفظ العقد الحالي — مصفوفة قراءة الفئات الحالية (دون تغيير):**

النطاق المسموح من الفئات (`AllowedCategories` في `ProjectDocumentService.cs`):

```
Legal, LandAndTitle, Permits, Plans, Engineering, Commercial, Financial, Correspondence, Other
```

مصفوفة القراءة الحالية (`CanAccessCategory` في `ProjectDocumentService.cs`):

| الفئة | شرط القراءة (باستثناء SYSTEM_ADMIN الذي يرى الكل) |
|---|---|
| Financial | `CanViewFinancials` (للقراءة ولأي عضو، بما في ذلك ProjectManager) |
| Commercial | `CanManageSales` |
| Engineering / Plans | `CanManageConstruction` (أو `CanManageDocuments` للقراءة) |
| Legal / LandAndTitle | `CanManageDocuments` |
| Permits / Correspondence / Other | أي عضو في المشروع (القيمة الافتراضية `true`) |
| بدون عضوية مشروع | لا قراءة لأي فئة |

**2. عدم توسيع القراءة:** لم يتم توسيع نطاق القراءة عن هذا العقد. لا قراءة مفتوحة للعامة، ولا تجاوز ضمني للأدوار. القراءة المالية مشروطة دائمًا بالقدرة الصريحة (`CanViewFinancials`)، وفق [ADR-0011](ADR/0011-project-estimated-budget-requires-financial-capability.md).

**3. إبقاء KYC/المالي منفصلين:** وثائق هوية العملاء (`IsCustomerIdentitySensitive`) لا تُقرأ إلا عند امتلاك قدرة منفصلة `customers.read` (`CanReadCustomerIdentityDocuments`)، وهي قدرة مستقلة عن `CanViewFinancials`. يظل قسم KYC وقسم المالي منفصلين منطقيًا وعلى مستوى القدرات.

### التحقق بعد الدمج — P1-08 (30 نوفمبر 2026)

تم دمج الشريحة على مرحلتين، ثم التحقق المستقل على commit الدمج:

| المسار | PR | Merge SHA |
|---|---|---|
| ASP.NET Core API — تضييق قراءة الفئات | [#314](https://github.com/younestech31/PROMO-GEST/pull/314) | `cb0ebeb1d4e91cddf672bf22336a603d4371facc` |
| Vite Preview — تكافؤ السياسة ورفض default allow | [#317](https://github.com/younestech31/PROMO-GEST/pull/317) | `5add2fecc6b0c0079cb7d02ae6f8b7f3bea0b479` |

على `main` عند `5add2fecc6b0c0079cb7d02ae6f8b7f3bea0b479`:
- CI [46378436149](https://github.com/younestech31/PROMO-GEST/actions/runs/46378436149) نجح **5/5**، بما فيها .NET 10/PostgreSQL 18 وProduction HTTPS evidence export.
- CodeQL [46378436198](https://github.com/younestech31/PROMO-GEST/actions/runs/46378436198) نجح **2/2**.
- أثبتت اختبارات API وPreview منع تجاوز ProjectManager، وفصل القراءة عن الرفع، وحفظ عزل KYC.

استكمال تغطية API: يضيف PR متابعة مستقلاً اختبار عضو يملك `CanManageConstruction` فقط؛ يجب أن يسمح له بقراءة وتنزيل `Permits`، ويحجب `Correspondence` و`Other`، ويرفض الرفع دون `CanManageDocuments`. لا تُعتبر هذه التغطية الإضافية مقبولة حتى ينجح PR المتابعة وتحقق دمجه على `main`.

### قرار المالك (مستوفى — 29 نوفمبر 2026)

**قرار المالك الصريح: فصل القراءة عن الإدارة.** اعتمد المالك المصفوفة التالية لقراءة الفئات:

| الفئة | شرط القراءة (القرار المعتمد) |
|---|---|
| Permits | `construction_or_documents` (CanManageConstruction أو CanManageDocuments) |
| Correspondence | `documents_only` (CanManageDocuments) |
| Other | `documents_only` (CanManageDocuments) |

**التنفيذ:** تم تطبيق القرار في `CanAccessCategory` (`src/PromoGest.Application/Services/ProjectDocumentService.cs`): تُطبّق قيود القراءة الجديدة على **كل** الأعضاء بما في ذلك ProjectManager (قبل تجاوز دور ProjectManager)، بينما تبقى سياسة الرفع وسلوك قراءة الفئات الأخرى (Financial/Commercial/Engineering/Plans/Legal/LandAndTitle) كما هي. الفئات الثلاث (Permits/Correspondence/Other) كانت سابقًا قابلة للقراءة لأي عضو (القيمة الافتراضية `true`) وأصبحت مقيدة بالقدرة الصريحة.

**التغطية الاختبارية:** تم توسيع `ProjectDocuments_EnforceCategoryNarrowing_AndIsolateCustomerIdentityDocuments` في `ApplicationSecurityAndFoundationTests.cs` لتغطية القواعد الجديدة: الحاملون للقدرة (CanManageDocuments) يقرأون الفئات الثلاث، وProjectManager بدون القدرات يُحظر عليه قراءة Permits/Correspondence/Other (إثبات أن القراءة لم تعد تُمنح بالدور وحده).

---

## P1-05 — إغلاق المرحلة (Phase 1 closure)

### القرار المُنجز هنا (ما يمكن إنجازه دون قرار مالك)

تم تنفيذ وتوثيق الجزء القابل للإنجاز من القرار: **ربط الأدلة المتحققة وحصر العوائق**.

**1. ربط الأدلة المتحققة (دليل الميزانية المعتمد):**

| الدليل | المرجع |
|---|---|
| سجل الإغلاق الآلي | `docs/evidence/p1-05-export-2026-11-27/closure-checks.json` |
| التشغيل المدمج | CI [46063031424](https://github.com/younestech31/PROMO-GEST/actions/runs/46063031424) — PASS5/5، الرأس `2a58c5c17feb03d947f85154cf6d9329d26adf50` |
| CodeQL المدمج | [46063031421](https://github.com/younestech31/PROMO-GEST/actions/runs/46063031421) — PASS2/2 |
| الالتزام المدمج | `1e636e0d0a045b5af2da570fea82ceb6628b5dd6` (PR #283، 2026-11-27 20:44:50Z) |
| التشغيل المستقل على main | CI [46065714805](https://github.com/younestech31/PROMO-GEST/actions/runs/46065714805) — PASS5/5، CodeQL [46065714950](https://github.com/younestech31/PROMO-GEST/actions/runs/46065714950) PASS2/2 |
| أدلة Production الأربعة ملفات | `docs/evidence/p1-05-production-2026-11-27/` (ar/fr × desktop/mobile) مع `provenance.json` و`manifest.json` |
| تقييم المعايير السبعة | [P1-05-BUDGET-BROWSER-ACCEPTANCE.md](P1-05-BUDGET-BROWSER-ACCEPTANCE.md) |

هذه أدلة تقنية معزولة على Linux (ASP.NET Core + PostgreSQL 18 حقيقيان، متصفح حقيقي). **هي ليست قبولًا مؤسسيًا أو قانونيًا، ولا تُستخدم لإغلاق سجل إغلاق المرحلة الذي يحمل الرقم نفسه.**

**2. حصر العوائق (العوائق المتبقية للإغلاق):**

| العائق | الحالة | المسؤول |
|---|---|---|
| قرار نطاق الإصدار (release scope) | مفتوح | المالك |
| اعتمادات المؤسسة (installation/operator) | مفتوحة | المؤسسة/المشغّل |
| الاعتمادات القانونية/المحاسبية | مفتوحة | المؤسسة/القانوني/المحاسبي |
| اعتمادات البلدية | مفتوحة | المؤسسة/البلدية |
| دليل الميزانية المعتمد (P1-05 budget) | **Done / Verified** (معتمد في Notion 27 نوفمبر) | — |

**لا يُغلق سجل إغلاق المرحلة P1-05 بقبول الميزانية الذي يحمل الرقم نفسه.** قبول الميزانية يُغلق المعايير السبعة التقنية فقط.

### قرار المالك (مستوفى — 29 نوفمبر 2026)

**قرار المالك: إطلاق النطاق التقني فقط.** يُطلق النطاق التقني المعزول المعتمد (الدليل المحقق للميزانية P1-05) كقبول تقني، **دون اعتباره قبولًا مؤسسيًا أو إغلاقًا للمرحلة**.

**التنفيذ:** تم تسجيل هذا القرار في هذه الوثيقة: دليل الميزانية P1-05 (المعايير السبعة + الأدلة الأربعة) معتمد كقبول تقني معزول. يظل سجل **إغلاق المرحلة P1-05** Blocked / Not Started، وتبقى الاعتمادات المؤسسية (التثبيت/المشغّل)، والقانونية، والمحاسبية، والبلدية مستقلة وغير مُختلَقة. لا تغيير في الكود أو الوقت التشغيلي أو النشر.

---

## الخلاصة

- **P1-08:** القرار **مستوفى**. الجزء القابل للإنجاز (حفظ العقد، عدم توسيع القراءة، فصل KYC/المالي) مُنجز وموثق، وقرار المالك الصريح (فصل القراءة عن الإدارة: Permits→construction_or_documents، Correspondence/Other→documents_only) **مُطبّق في الكود** مع تغطية اختبارية.
- **P1-05:** القرار **مستوفى**. الجزء القابل للإنجاز (ربط الأدلة المتحققة وحصر العوائق) مُنجز وموثق، وقرار المالك (إطلاق النطاق التقني فقط كقبول تقني، دون اعتباره قبولًا مؤسسيًا أو إغلاقًا للمرحلة) **مُسجّل**. يظل إغلاق المرحلة Blocked مع بقاء الاعتمادات المؤسسية/القانونية مستقلة.

كل ما سبق توثيق وقرارات تنفيذية فقط؛ تغيير P1-08 يقتصر على مصفوفة صلاحيات قراءة الفئات واختباراتها، ولا يمس وقت التشغيل، الترحيل، البيانات التشغيلية، النشر، أو الموافقات المؤسسية.
