---
name: Multi-domain FBR platform
overview: Research-backed plan to unify Pakistan FBR/PRAL integration across wholesale (InvoiceHub), pharmacy retail/B2B (MedCounter), and service-sector mandates (doctors/hospitals/labs), using a shared fiscal kernel and domain-specific invoice builders—while keeping separate deployable products.
todos:
  - id: compliance-matrix
    content: Draft fbr-multi-sector-matrix.md covering FBR (federal) + provincial (PRA/SRB/KPRA/BRA) obligations per domain
    status: pending
  - id: pral-service-spike
    content: "PRAL sandbox spike: service-line DI (SN009+) + hospital B2B goods; document payloads"
    status: pending
  - id: fiscal-core-scaffold
    content: Scaffold Pakistan.Fiscal.Core from InvoiceHub FbrPralClient + DiV112 mapper + tests
    status: pending
  - id: MedCounter-bridge
    content: Plan MedCounter adapter to kernel; align DigitalInvoicingPayloadBuilder with full DI v1.12
    status: pending
  - id: clinic-profile-defer
    content: Design Clinic/Hospital FiscalProfile interfaces for SRO 428 compliance (already enforceable for fee >= Rs 500)
    status: pending
  - id: provincial-tax-research
    content: Document PRA (Punjab) eIMS and SRB (Sindh) medical service tax integration requirements
    status: pending
isProject: false
---

# Generic FBR / PRAL platform across domains

**Last updated:** 3 December 2026  
**Research verified against:** FBR official PDFs, KPMG alerts, provincial authority schedules

---

## Architecture Decision: Multi-Tenant SaaS (3 Dec 2026)

**Decision:** Multi-tenant SaaS architecture from day one

**Context:** Target market is hybrid (start with one hospital chain, expand to SaaS for multiple independent organizations). All provinces must be supported (Punjab/PRA, Sindh/SRB, KP/KPRA, Balochistan/BRA, ICT/FBR).

**Rationale:**
1. **Different NTNs** - Each hospital/clinic is a separate legal entity with its own FBR credentials, Bearer tokens, and IP whitelist requirements
2. **Provincial tax isolation** - Punjab clinic needs FBR + PRA (eIMS); Sindh clinic needs FBR + SRB; different configurations per tenant
3. **Patient data privacy** - PHC raised confidential data concerns; strict RLS isolation is legally prudent
4. **Retrofit cost** - MedCounter's tenant infrastructure evolved over 60+ migrations; building it in later would be expensive
5. **SaaS readiness** - Subscription billing, usage metering, tenant onboarding are needed when expanding

**Implementation strategy:**

| Source | What to lift | Purpose |
|--------|--------------|---------|
| **InvoiceHub** | `FbrPralClient`, `FbrDiV112PayloadMapper`, reference APIs, sandbox scenarios | Fiscal kernel (proven PRAL integration) |
| **MedCounter** | `TenantMiddleware`, RLS migrations (003, 066), `TenantContextAccessor`, outbox pattern, tenant billing | Multi-tenant SaaS infrastructure |

**Tenant model:**
- **Tenant** = One hospital/clinic organization (one NTN holder)
- **Outlet** = Branch/department (OPD, pharmacy counter, lab) - multiple per tenant, each may have its own POS ID
- **Provincial rail** = Per-tenant config (PRA for Punjab tenant, SRB for Sindh tenant, etc.)

---

## Critical regulatory corrections

> **Important:** The original analysis incorrectly presented SRO 288(I)/2026 as the main driver for doctors/hospitals. This section corrects that.

### What is ALREADY ENFORCEABLE (not draft)

| SRO | Date | Status | Key coverage |
|-----|------|--------|--------------|
| **SRO 428(I)/2024** | 22 March 2024 | **FINAL, effective 1 July 2024** | Medical providers (fee ≥ Rs 500), diagnostic labs, private hospitals, restaurants, hotels, salons, accountants, Tier-1 retailers |
| **SRO 709/2025** | 22 April 2025 | **FINAL** | Sales Tax DI mandatory: corporate from 1 June 2025, non-corporate from 1 July 2025 |
| **SRO 69(I)/2025** | 29 January 2025 | **FINAL** | Chapter XIV Sales Tax Rules — licensed integrator procedure |
| **SRO 2071(I)/2025** | 3 November 2025 | **FINAL** | Withholding threshold triggers: 236G > Rs 100k or 236H > Rs 500k → mandatory Tier-1 integration |

### What is DRAFT only (NOT enforceable)

| SRO | Date | Status | Notes |
|-----|------|--------|-------|
| **SRO 288(I)/2026** | 18 February 2026 | **DRAFT** — no final notification, no IT General Order | Proposes expanded Chapter VIIA Income Tax Rules; PMA strike Sept 2026; PHC court stay Nov 2026 |

### Provincial sales tax (SEPARATE from FBR)

| Authority | Medical coverage | E-invoicing |
|-----------|-----------------|-------------|
| **PRA (Punjab)** | Consultation > Rs 1,500 taxable; hospital bed > Rs 6,000/day taxable; 16% rate | **eIMS** mandatory for businesses > Rs 10M turnover |
| **SRB (Sindh)** | Medical practitioners/hospitals since 1 July 2024; 15% rate | Circular 07/2024, 08/2024 |
| **KPRA (KP)** | Per schedule | Own system |
| **BRA (Balochistan)** | Per schedule | Own system |
| **ICT (Islamabad)** | FBR administers | FBR DI |

**Key insight:** A clinic in Punjab faces **both** FBR (SRO 428) **and** PRA (eIMS) obligations — two different integrations.

**Provincial API shapes (research required):**

| Authority | Portal | API Status | Notes |
|-----------|--------|------------|-------|
| **PRA (Punjab)** | eims.pra.punjab.gov.pk | Active | Web portal; API docs via registration; JSON/XML |
| **SRB (Sindh)** | srb.gos.pk | Partial | Circular-based; less automated than PRA |
| **KPRA (KP)** | kpra.gov.pk | Unknown | Needs research |
| **BRA (Balochistan)** | bra.gov.pk | Unknown | Needs research |

**PRA eIMS integration (Punjab priority):**
- Register business on eIMS portal
- Obtain API credentials
- POST invoice data (similar shape to FBR but different fields)
- Turnover threshold: Rs 10M → mandatory integration

> **Action required:** Register test account on PRA eIMS and document API shape in Phase 0.

---

## FBR API version

**Current:** DI API **v1.12** (last updated 24 July 2025)  
**No v1.13 exists** — do not wait for a newer version.

---

## Executive summary (corrected)

FBR coverage in Pakistan is **not one API** but **overlapping mandates**:

| Mandate | Legal basis | Who it hits | Integration shape | Your existing work |
|--------|-------------|-------------|-------------------|-------------------|
| **Digital Invoicing (DI) v1.12** | Sales Tax — S.R.O. 709 (Apr 2025); Ch. XIV Sales Tax Rules | **All** sales-tax registered persons (corporate + non-corporate) | Bearer token (IRIS/PRAL), `POST …/di/postinvoicedata`, JSON with `hsCode`, `saleType`, GST lines | [**InvoiceHub**](D:\Etc\InvoiceHub-FBR-Tax-) — synchronous PRAL, mapper, sandbox SN001–SN028 |
| **Income Tax POS (SRO 428)** | Income Tax Rules Ch. VIIA — **S.R.O. 428(I)/2024** — **FINAL, effective 1 July 2024** | Restaurants, hotels, salons, **medical providers (fee ≥ Rs 500)**, **labs**, **private hospitals**, accountants, Tier-1 retailers, schools | Per-outlet **POS ID**, real-time post, QR on receipt, licensed integrator | [**MedCounter**](D:\Etc\4----- AM-Logics-Projects\Erp-Infrastructure-Main\3-MedCounter) — async **outbox** (`FiscalPost`), [`Tier1FiscalPayloadBuilder`](D:\Etc\4----- AM-Logics-Projects\Erp-Infrastructure-Main\3-MedCounter\src\MedCounter.Application\Fiscal\Tier1FiscalPayloadBuilder.cs) |
| **Tier-1 retail POS** | Sales Tax Act §23(6); Ch. XIV; **SRO 2071(I)/2025** | Tier-1 retailers (chains, AC malls, electricity > Rs 12 lakh, area > 1000 sq ft, withholding thresholds) | Same as above | Same |
| **Provincial services tax** | PRA Act 2012 (Punjab), SRB Act 2011 (Sindh), etc. | Medical services above thresholds per province | **Separate** provincial e-invoicing (eIMS for PRA) | **Not implemented** |

**Lawyers / advocates:** Not named in any FBR schedule (item 11 is **accountants** only). Plan: **monitor** FBR notifications.

```mermaid
flowchart TB
  subgraph federal [FBR_Federal]
    DI[Sales_Tax_DI_v1_12_SRO709]
    IT[Income_Tax_POS_SRO428_FINAL]
    T1[Tier1_SRO2071_thresholds]
  end
  subgraph provincial [Provincial_Authorities]
    PRA[Punjab_PRA_eIMS]
    SRB[Sindh_SRB]
    KPRA[KP_KPRA]
  end
  subgraph domains [Domain_apps]
    WH[Wholesale_InvoiceHub]
    RX[Pharmacy_MedCounter]
    CL[Clinic_doctor_billing]
    HOS[Hospital_mixed]
  end
  subgraph gateways [Integration_endpoints]
    GW[gw.fbr.gov.pk]
    EIMS[eims.pra.punjab.gov.pk]
  end
  WH --> DI
  RX --> T1
  RX --> DI
  CL --> IT
  CL --> DI
  CL --> PRA
  HOS --> T1
  HOS --> DI
  HOS --> PRA
  DI --> GW
  IT --> GW
  T1 --> GW
  PRA --> EIMS
```

---

## Merge vs separate solutions — recommendation

> **Update (3 Dec 2026):** Multi-tenancy confirmed as requirement. The recommendation below is updated accordingly.

### Architecture comparison

| Aspect | InvoiceHub | MedCounter |
|--------|------------|--------------|
| **Structure** | 2-project monolith (Api + Data) | 7-project Clean Architecture |
| **Framework** | .NET 10, EF Core hints | .NET 10, Dapper only |
| **Posting** | Synchronous 30s HTTP | Async outbox (never blocks sale) |
| **Tenancy** | Single-tenant (one distributor at a time) | Multi-tenant SaaS |
| **FBR features** | Full DI v1.12 mapper, sandbox scenarios, Third Schedule, reduced rate | Tier-1 POS + partial DI builder |
| **UI** | React + MUI | React + MUI + Store Agent |

### Recommendation: **Keep separate products, extract shared fiscal kernel**

**Why NOT merge into one solution:**

1. **Different business models** — wholesale back-office (InvoiceHub) vs retail POS counter (MedCounter) have fundamentally different UX and performance requirements
2. **Different tenancy** — single-tenant vs multi-tenant SaaS
3. **Different posting models** — sync (operator waits) vs async (POS never blocks)
4. **Domain complexity** — pharmacy has compliance rules (Schedule G, MRP, controlled drugs) that don't apply to wholesale
5. **Deployment** — separate products can be deployed/scaled independently

**What TO share (Pakistan.Fiscal.Core):**

1. PRAL HTTP client (DI v1.12 + Tier-1)
2. Payload mappers with extensibility hooks
3. Reference data APIs (provinces, UOM, HS_UOM)
4. Field normalizers (NTN 7-digit, CNIC 13-digit)
5. Tax rate models (never hardcoded)
6. Sandbox scenario helpers

**Deployment options:**

- **Option A (recommended):** Shared NuGet package embedded in both solutions
- **Option B:** Central Fiscal Hub API if you need unified token management across 10+ products
- **Option C:** Keep fiscal code duplicated (not recommended — mapper drift risk)

---

## Domain-by-domain: business, PRAL setup, invoices, taxes

### 1. Wholesale / distributors (InvoiceHub) — **DI reference implementation**

**Business:** B2B sale of taxable goods to retailers; trade discounts, margins, carton math, Third Schedule FMCG.

**PRAL / IRIS configuration** (documented in [InvoiceHub `fbr-integration.md`](D:\Etc\InvoiceHub-FBR-Tax-\docs\external\fbr-integration.md)):

- Register seller as **NTN or CNIC** (exclusive) in IRIS; obtain **5-year Bearer token** (sandbox vs production token picks URL).
- **Static IP whitelist** on VPS for each NTN.
- Sandbox: assign **`scenarioId`** on distributor — UI supports **SN001, SN002, SN008, SN026, SN027, SN028** ([`fbr-sandbox-scenarios-guide.md`](D:\Etc\InvoiceHub-FBR-Tax-\docs\external\fbr-sandbox-scenarios-guide.md)).
- Preflight: **`GET /pdi/v2/HS_UOM`** before post; buyer `buyerRegistrationType` must match PRAL buyer profile (error 0053).
- **Licensed integrator:** PRAL (free on demand per FBR FAQ); private integrators optional.

**Invoice build:** `FbrDiV112PayloadMapper` — seller/buyer provinces, line `valueSalesExcludingST`, `salesTaxApplicable`, Third Schedule `fixedNotifiedValueOrRetailPrice`, `furtherTax = 0` (236H internal only).

**Taxes:** **GST** on goods — standard 18%, reduced + SRO serial (SN028), Third Schedule on **MRP** (SN008/SN027). Advance/withholding on summary only, not in PRAL payload.

**Posting model:** **Synchronous** 30s HTTP; idempotency UUID; immutable `FbrSubmissions` log.

---

### 2. Medical store / pharmacy (MedCounter)

**Business:** Retail OTC/Rx goods (often **Tier-1** if outlet qualifies); **B2B panel** sales to clinics/hospitals with buyer NTN.

**PRAL configuration today:**

- **Tier-1:** per-tenant `SellerNtnCnic`, `DefaultPosId`, `Tier1Endpoint`; outlet `FiscalMode` = `None` | `Tier1Pos` | `DigitalInvoicing` | `Both` ([`workers-and-fiscal.md`](D:\Etc\4----- AM-Logics-Projects\Erp-Infrastructure-Main\3-MedCounter\docs\technical\workers-and-fiscal.md)).
- **Digital invoicing:** `DigitalInvoicingEndpoint` + buyer NTN on panel khata ([`digital-invoicing-b2b/logic.md`](D:\Etc\4----- AM-Logics-Projects\Erp-Infrastructure-Main\3-MedCounter\docs\features\digital-invoicing-b2b\logic.md)).

**Invoice build:**

- Tier-1: [`Tier1FiscalPayloadBuilder`](D:\Etc\4----- AM-Logics-Projects\Erp-Infrastructure-Main\3-MedCounter\src\MedCounter.Application\Fiscal\Tier1FiscalPayloadBuilder.cs) — `PosId`, `Usin`, line `HsPctCode`, `TaxRate`, quantities in **base units** (loose units compliance).
- DI: [`DigitalInvoicingPayloadBuilder`](D:\Etc\4----- AM-Logics-Projects\Erp-Infrastructure-Main\3-MedCounter\src\MedCounter.Application\Fiscal\DigitalInvoicingPayloadBuilder.cs) — slimmer line shape; certification **#117 on hold**.

**Taxes:** **Sales tax on medicines** via batch/MRP cap at POS; panel pricing capped at MRP. Same GST concepts as wholesale but **no** trade-margin FBR fields yet on DI path — gap vs InvoiceHub richness.

**Posting model:** **Async outbox** (sale never waits on PRAL) — correct for POS hot path; backlog UI + Store Agent QR print.

**SRO 288 (draft):** Pharmacy **retail** may already fall under **Tier-1 / retailer** schedules in sales tax; draft IT chapter adds **parallel** obligations for some retailer profiles — treat as **compliance matrix row** until final IT General Order.

---

### 3. Doctors / clinics (private practice) — **ALREADY COVERED by SRO 428(I)/2024**

> **Critical correction:** Doctors/clinics with fee >= Rs 500 are **already required** to integrate under **SRO 428(I)/2024** (effective 1 July 2024). The draft SRO 288(I)/2026 is an expansion attempt, not the primary mandate.

**Business:** Professional **services** (consultation, procedures).

**Current legal status (ENFORCEABLE NOW):**
- **SRO 428(I)/2024 Schedule item 6:** "All medical service providers including dentists, physiotherapists, plastic surgeons, hair implant surgeons, and veterinary doctors" — **exclusion:** where fee charges are less than Rs 500
- **Provincial:** PRA (Punjab) taxes consultation > Rs 1,500 at 16%; requires eIMS if turnover > Rs 10M
- **Court challenges:** PHC Abbottabad stay (Nov 2026) on coercive enforcement — not on the law itself

**PRAL setup:**
- Same IRIS token flow as other sectors
- Sandbox scenarios: **SN009–SN025** (services/manufacturing) in FBR PDF — **not** in InvoiceHub picker
- May need **service HS/PCT codes** (not FMCG HS)
- Buyer often **unregistered patient** (CNIC optional)

**Invoice shape:** Service lines — description, fee, **no carton/UOM**; possible **provincial** or **withholding (WHT)** lines **internal** to ERP, mirroring InvoiceHub’s `furtherTax = 0` pattern unless FBR mandates otherwise.

**Taxes:**
- **Income tax:** On professional receipts (primary)
- **Sales tax:** Only if registered and supplying taxable services/goods — **do not assume 18% GST**
- **Provincial:** PRA 16% on consultation > Rs 1,500 (Punjab); SRB 15% (Sindh) per circular 07/2024

**Product implication:** New app or module: appointment → bill → fiscal post; **minimal POS**; strong **patient privacy** (PHC raised confidential data concerns).

**Dual integration risk:** A Punjab clinic may need **both** FBR (SRO 428) **and** PRA (eIMS) — plan for two fiscal rails.

---

### 4. Hospitals / diagnostic labs — **ALREADY COVERED by SRO 428(I)/2024**

> **Note:** Labs and private hospitals are in **SRO 428(I)/2024 Schedule item 7** without the Rs 500 fee exclusion that doctors have.

**Business:** **Mixed** — pharmacy wing (goods), lab tests (services), bed charges, procedures.

**Current legal status (ENFORCEABLE NOW):**
- **SRO 428(I)/2024 Schedule item 7:** "Pathological laboratories, medical diagnostic laboratories including X-Rays, CT Scan, M.R. Imaging etc." and "Private hospitals or medical care centres"
- **No fee exclusion** — all covered regardless of charge amount
- **Provincial:** PRA taxes hospital bed > Rs 6,000/day at 16%

**PRAL setup:**

- Often **one NTN**, multiple **outlets/POS IDs** (pharmacy counter vs OPD vs lab).
- **B2B:** DI to corporate panels (like MedCounter panel flow).

**Invoice build:** **Split document model** — goods lines → DI/Tier-1 goods mapper; service lines → service mapper; single receipt with merged QR/IRN only if FBR allows combined post (validate with PRAL sandbox).

**Taxes:** Goods taxed as medicines/supplies; diagnostics may differ; exemptions for certain health services — **matrix per line category**.

---

### 5. Lawyers — **monitor only** (per your choice)

Watch **FBR Income Tax General Orders** and Sales Tax notifications. **Current status:** Not in SRO 428 schedule (item 11 is **accountants/CAs/CMAs** only). If added later: likely S.R.O. 709 DI for registered firms.

---

## Configuration checklist (all domains that post to PRAL)

| Step | DI v1.12 (InvoiceHub pattern) | Tier-1 (MedCounter pattern) |
|------|------------------------------|-------------------------------|
| IRIS identity | NTN **or** CNIC | Same + **POS registration** per outlet |
| Token | Encrypt at rest; sandbox vs prod URLs | Tenant endpoint override or global `Fbr:Tier1PostDataUrl` |
| Network | Whitelist integrator/server IP | Same |
| Sandbox | `scenarioId` per sector | Tier-1 sandbox endpoints + mock client |
| Reference data | Provinces, UOM, HS_UOM, SaleTypeToRate | HS PCT on products, tax profiles |
| Buyer rules | `buyerRegistrationType`, NTN 7-digit norm | Walk-in vs panel NTN for DI |
| Receipt | QR v2.0 1×1 in, FBR logo | Store Agent thermal print |
| Audit | Full request/response JSON | `fiscal.FiscalLog` + sale fiscal status |

---

## Recommended generic architecture (flexible deployment)

Because you’re **unsure about one hub vs separate solutions**, use a **strangler** that works either way:

### Layer A — **Fiscal kernel** (extractable shared .NET project)

Proposed package (new repo or folder under a parent `Etc` solution): `Pakistan.Fiscal.Core`

| Concern | Contents | Lift from |
|---------|----------|-----------|
| HTTP | `PralDiClient`, timeout, parse validation `statusCode: 00` | [`FbrPralClient.cs`](D:\Etc\InvoiceHub-FBR-Tax-\backend\src\FbrInvoicing.Api\Infrastructure\Fbr\FbrPralClient.cs) |
| Reference | Province/UOM/HS_UOM cache | `FbrReferenceClient.cs` |
| Normalization | `ToFbrRegistrationNumber` (NTN 7 / CNIC 13) | InvoiceHub `FieldNormalizer` |
| Tax metadata | Sale type, rate %, SRO schedule/serial — **DB-driven, never hardcoded** | InvoiceHub `TaxRates` |
| Contracts | `FiscalDocument`, `FiscalLine`, `FiscalParty`, `FiscalPostResult` | New — **canonical** |
| Mappers | `IDiV112Mapper`, `ITier1PosMapper` | InvoiceHub mapper + MedCounter builders |
| Optional | `IFiscalSubmissionStore`, idempotency | InvoiceHub sync; MedCounter log schema |

**No UI, no inventory** in the kernel — domain apps keep those.

### Layer B — **Vertical profiles** (plugins)

```text
FiscalProfile: PharmacyRetail   → Tier1 + optional DI B2B; HS on SKUs; MRP/Third Schedule rules
FiscalProfile: PharmacyWholesale→ DI v1.12 only; margin/MRP enricher (InvoiceHub enricher)
FiscalProfile: Clinic           → Service lines; IT-POS adapter stub; fee thresholds
FiscalProfile: Hospital         → Composite builder (goods + services)
```

Each profile implements:

- `ICanonicalInvoiceBuilder` — domain sale → `FiscalDocument`
- `IFiscalRailSelector` — which rail(s) for this transaction
- `ISandboxScenarioResolver` — sandbox ID for certification

### Layer C — **Posting policy** (per product — do not force one model)

| Profile | Recommended posting | Rationale |
|---------|---------------------|-----------|
| Wholesale / back-office | **Sync** (InvoiceHub today) | Operator waits for IRN before stock finalize pattern |
| Retail POS | **Async outbox** (MedCounter today) | Performance + offline resilience |
| Clinic/hospital desk | **Async** or sync configurable | Low volume; privacy retries |

If a **central Fiscal Hub API** is later desirable, Layer A becomes the hub’s engine; domain apps send `FiscalDocument` + policy. If not, **embed the same DLL** in separate solutions — no blocking dependency.

### Layer D — **Domain interfaces** (separate UIs)

Keep **separate deployable products** with shared kernel:

- **InvoiceHub** — distributors (already built)
- **MedCounter** — pharmacy POS/admin (bridge Tier1/DI mappers to kernel)
- **Future:** thin `ClinicBill` / `HospitalBilling` apps reusing kernel + clinic/hospital profiles

Shared **optional** web package: `@MedCounter/fiscal-ui` — connection test, submission log, backlog (port [`FbrLogPage`](D:\Etc\InvoiceHub-FBR-Tax-\web\src\features\fbr-log\FbrLogPage.tsx) patterns).

---

## Gap analysis: what to build vs reuse

| Capability | InvoiceHub | MedCounter | Action for generic platform |
|------------|------------|--------------|----------------------------|
| **Multi-tenant SaaS** | Single-tenant only | Full RLS, tenant middleware, billing | **Lift** MedCounter tenant infra |
| DI v1.12 full line math | Yes | Partial DI builder | **Unify** on kernel mapper + pharmacy enricher hooks |
| Tier-1 POS | No | Yes | **Move** Tier1 client + builder to kernel |
| Third Schedule / reduced rate | Yes | Product tax profiles exist | Share **sale type resolver** |
| Sandbox scenarios | 6 retail/FMCG IDs | Mock only (#117 hold) | Add **profile-specific scenario packs** |
| Service invoices SN009+ | No | No | **Spike** with PRAL sandbox + tax advisor |
| Income-tax POS (SRO 288) | No | No | **Watch** final rules; adapter interface only |
| Async vs sync | Sync | Async | **IPostingDispatcher** interface, two implementations |
| Provincial tax (PRA/SRB) | No | No | **New** provincial rail adapters per tenant config |

---

## Implementation phases

### Phase 0 — Compliance & product research (2–3 weeks, mostly docs)

- Author [`docs/domain/pakistan-compliance/fbr-multi-sector-matrix.md`](D:\Etc\4----- AM-Logics-Projects\Erp-Infrastructure-Main\3-MedCounter\docs\domain\pakistan-compliance\compliance-matrix.md) (extend compliance area): rows per domain × rail × tax type × draft/final legal status.
- Track **SRO 288** finalization, **IT General Order**, and **#117** resume criteria.
- PRAL sandbox **spike**: one service invoice (clinic-style) using official SN009+ doc; record payload + errors.

**Deliverable:** matrix + decision log (no code required to start Phase 1).

### Phase 1 — Fiscal kernel + tenant infrastructure extraction

**Fiscal kernel** (from InvoiceHub):
- Create `Pakistan.Fiscal.Core` with DI client, normalizer, reference APIs, `FiscalDocument` model
- Port unit tests from [`FbrDiV112PayloadMapperTests`](D:\Etc\InvoiceHub-FBR-Tax-\backend\tests\FbrInvoicing.Tests\Fbr\FbrDiV112PayloadMapperTests.cs), [`FbrPralClientTests`](D:\Etc\InvoiceHub-FBR-Tax-\backend\tests\FbrInvoicing.Tests\Fbr\FbrPralClientTests.cs)
- InvoiceHub references package; **behavior parity** gate (golden JSON fixtures)

**Tenant infrastructure** (from MedCounter):
- Port `TenantMiddleware`, `TenantContextAccessor`, `TenantHeaderAllowlist` patterns
- Port RLS migrations: `003_row_level_security.sql`, `066_row_level_security_tenant_tables.sql`
- Port outbox pattern: `OutboxDispatcherWorker`, `FiscalPost` / `FiscalDigitalPost` message types
- Port tenant config: `ITenantPosSettingsRepository`, per-tenant FBR credentials storage (encrypted at rest)

### Phase 2 — MedCounter bridge (3–4 weeks)

- Replace inline DI/Tier1 infrastructure with kernel adapters; keep **outbox handlers** unchanged.
- Align DI line payload with InvoiceHub where B2B panel sales need `saleType`/SRO fields.
- Resume **#117** certification using shared golden files.

### Phase 3 — Clinic / hospital profile (after legal clarity)

- `FiscalProfile.Clinic` + minimal billing API; defer IT-POS until General Order.
- Hospital: composite builder + multi-outlet POS ID mapping.

**medtax domain model:**
```
Tenant (Hospital/Clinic)
├── Outlets (OPD, Pharmacy, Lab, Ward)
│   ├── PosId (FBR)
│   └── FiscalMode (Tier1 | DI | Both | None)
├── Patients
│   ├── MrNumber (Medical Record Number)
│   ├── CNIC (encrypted) / Passport
│   ├── Province (for tax calculation)
│   └── Contact
├── Services (consultation, procedure, lab test)
│   ├── ServiceCode
│   ├── Description
│   ├── DefaultFee
│   └── HsCode (for FBR service posting)
├── Billings
│   ├── Patient
│   ├── Outlet
│   ├── Lines (services + goods)
│   ├── TaxBreakdown (GST, provincial)
│   ├── PaymentStatus
│   └── FiscalStatus
├── CreditNotes (returns)
│   ├── OriginalBilling
│   ├── Reason
│   ├── Lines (reversed items)
│   └── FiscalStatus
└── FiscalConfig
    ├── FbrCredentials (NTN, Bearer token, encrypted)
    ├── ProvincialRail (PRA | SRB | KPRA | BRA | None)
    └── ProvincialCredentials (encrypted)
```

**Medical-specific validation rules:**
- Fee >= Rs 500 triggers FBR obligation (SRO 428)
- Patient CNIC required for registered buyer posting
- Service codes mapped to FBR HS codes
- Bed charges > Rs 6,000/day triggers PRA (Punjab)
- Consultation > Rs 1,500 triggers PRA (Punjab)

### Phase 4 — Optional Fiscal Hub API

- Only if multiple products need **central token vault and submission search**; otherwise stay embedded.

### Phase 5 — Testing

**Unit tests:**
- Calculation functions (tax, money rounding)
- FluentValidation validators
- FBR payload mappers (golden JSON fixtures)

**Integration tests:**
- API endpoints (happy path + error cases)
- RLS tenant isolation (`RlsTenantIsolationTests`)
- Outbox message processing

**Smoke tests:**
- Patient → Billing → Fiscal Submit → Report
- Run on every deployment

**Load tests (k6):**
- 50 billings/minute
- 20 fiscal posts/minute
- P95 latency < 500ms

### Phase 6 — Security Audit

**Scope:**
- Authentication/Authorization review
- PHI protection verification (CNIC encryption, log masking)
- RLS tenant isolation testing
- API input validation audit
- Credential storage review
- OWASP Top 10 checklist
- Penetration testing (optional external audit)

---

## Risks and mitigations

| Risk | Mitigation |
|------|------------|
| **Dual mandates** (Sales Tax DI + Income Tax POS) for same clinic | Compliance matrix + `IFiscalRailSelector`; never double-post same sale without explicit rule |
| **Regulatory churn** (draft SRO, court stays) | Feature flags per vertical; `monitor` lawyers |
| **Mapper drift** between InvoiceHub and MedCounter | Single kernel mapper + vertical enrichers |
| **Patient data on FBR payloads** | Minimize buyer PHI; legal review before clinic go-live |
| **Service tax ambiguity** | Tax advisor sign-off on sale types; sandbox-first |
| **Multi-tenant data leakage** | SQL RLS as defense-in-depth; `RlsTenantIsolationTests` integration tests (MedCounter pattern) |
| **Provincial rail complexity** | Per-tenant `ProvincialTaxConfig`; feature flags per provincial integration; start Punjab-only, add others incrementally |
| **IP whitelist per NTN** | Document ops procedure; consider shared proxy for managed SaaS or per-tenant static IP allocation |
| **FBR token expiry** | 5-year tokens; calendar reminder + dashboard alert 90 days before expiry |
| **Provincial API changes** | PRA/SRB APIs may change; abstract behind `IProvincialFiscalClient` interface |
| **Offline clinic scenarios** | Queue locally, sync when online; conflict resolution for fiscal status |

---

## Security and Data Protection

### Patient Data Protection (PHI)

| Concern | Mitigation |
|---------|------------|
| **CNIC storage** | Store hashed for search; decrypt only for FBR payload |
| **Logs** | Mask CNIC/phone in Serilog output; never log full patient names |
| **FBR payloads** | Minimize PHI; buyer name can be anonymized unless NTN buyer |
| **Audit trail** | Log who accessed which patient record (view, edit, fiscal submit) |
| **Data retention** | Fiscal records 6 years (FBR); patient data per healthcare regulations |

### Authentication and Authorization

**JWT claims (extend MedCounter pattern):**
```
{
  "sub": "userId",
  "tenant_id": "tenantId",
  "outlet_id": "outletId",  // Current outlet context
  "role": ["Admin", "Doctor", "Receptionist", "Cashier"],
  "permissions": ["billing.create", "fiscal.submit", "patient.view"]
}
```

**Role matrix:**

| Role | Patient | Billing | Fiscal Submit | Settings | Reports |
|------|---------|---------|---------------|----------|---------|
| **Admin** | CRUD | CRUD | Yes | CRUD | All |
| **Doctor** | View | Create (own) | No | No | Own |
| **Receptionist** | CRUD | Create | No | No | Daily |
| **Cashier** | View | Update (payment) | Yes | No | Collection |

### Encryption

- FBR Bearer tokens: AES-256 at rest (like InvoiceHub)
- Provincial credentials: Same encryption
- Database: SQL Server TDE for production
- CNIC: Consider column-level encryption

---

## Database Schema (medtax)

### Core Tables

```sql
-- Tenant isolation via RLS (from MedCounter pattern)
CREATE TABLE tenant.Tenants (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Slug NVARCHAR(64) UNIQUE NOT NULL,
    NtnCnic NVARCHAR(15) NOT NULL,  -- 7-8 NTN or 13 CNIC
    Province NVARCHAR(50) NOT NULL,
    IsActive BIT DEFAULT 1,
    CreatedAtUtc DATETIME2 DEFAULT GETUTCDATE()
);

CREATE TABLE org.Outlets (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId UNIQUEIDENTIFIER NOT NULL REFERENCES tenant.Tenants(Id),
    Name NVARCHAR(100) NOT NULL,
    OutletType TINYINT NOT NULL,  -- 1=OPD, 2=Pharmacy, 3=Lab, 4=Ward
    FiscalMode TINYINT DEFAULT 0, -- 0=None, 1=Tier1, 2=DI, 3=Both
    PosId NVARCHAR(50) NULL,      -- FBR POS ID for Tier-1
    IsActive BIT DEFAULT 1
);

CREATE TABLE patient.Patients (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId UNIQUEIDENTIFIER NOT NULL,
    MrNumber NVARCHAR(20) NOT NULL, -- Medical Record Number
    Name NVARCHAR(100) NOT NULL,
    CnicHash VARBINARY(64) NULL,    -- For search
    CnicEncrypted VARBINARY(256) NULL, -- For FBR payload
    Phone NVARCHAR(15) NULL,
    Province NVARCHAR(50) NOT NULL,
    District NVARCHAR(100) NOT NULL,
    Address NVARCHAR(500) NULL,
    CreatedAtUtc DATETIME2 DEFAULT GETUTCDATE(),
    UNIQUE(TenantId, MrNumber)
);

CREATE TABLE catalog.Services (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId UNIQUEIDENTIFIER NOT NULL,
    Code NVARCHAR(20) NOT NULL,
    Description NVARCHAR(200) NOT NULL,
    Category TINYINT NOT NULL,  -- 1=Consultation, 2=Procedure, 3=LabTest, 4=Radiology
    DefaultFee DECIMAL(12,2) NOT NULL,
    HsCode NVARCHAR(10) NULL,   -- FBR HS/PCT code for services
    IsActive BIT DEFAULT 1,
    UNIQUE(TenantId, Code)
);

CREATE TABLE billing.Billings (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId UNIQUEIDENTIFIER NOT NULL,
    OutletId UNIQUEIDENTIFIER NOT NULL REFERENCES org.Outlets(Id),
    PatientId UNIQUEIDENTIFIER NOT NULL REFERENCES patient.Patients(Id),
    InvoiceNumber NVARCHAR(50) NOT NULL,
    InvoiceDate DATE NOT NULL,
    Subtotal DECIMAL(12,2) NOT NULL,
    TaxAmount DECIMAL(12,2) NOT NULL,
    GrandTotal DECIMAL(12,2) NOT NULL,
    PaymentStatus TINYINT DEFAULT 0, -- 0=Unpaid, 1=Partial, 2=Paid
    FiscalStatus TINYINT DEFAULT 0,  -- 0=NotRequired, 1=Pending, 2=Posted, 3=Failed
    FbrIrn NVARCHAR(100) NULL,
    FbrQrData NVARCHAR(MAX) NULL,
    CreatedByUserId UNIQUEIDENTIFIER NOT NULL,
    CreatedAtUtc DATETIME2 DEFAULT GETUTCDATE(),
    UNIQUE(TenantId, InvoiceNumber)
);

CREATE TABLE billing.BillingLines (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    BillingId UNIQUEIDENTIFIER NOT NULL REFERENCES billing.Billings(Id),
    ServiceId UNIQUEIDENTIFIER NULL REFERENCES catalog.Services(Id),
    ProductId UNIQUEIDENTIFIER NULL,  -- If goods (pharmacy)
    Description NVARCHAR(200) NOT NULL,
    Quantity INT NOT NULL DEFAULT 1,
    Rate DECIMAL(12,2) NOT NULL,
    Amount DECIMAL(12,2) NOT NULL,
    TaxRate DECIMAL(5,2) NOT NULL,
    TaxAmount DECIMAL(12,2) NOT NULL,
    LineType TINYINT NOT NULL  -- 1=Service, 2=Goods
);

CREATE TABLE fiscal.FiscalSubmissions (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId UNIQUEIDENTIFIER NOT NULL,
    BillingId UNIQUEIDENTIFIER NOT NULL REFERENCES billing.Billings(Id),
    FiscalRail TINYINT NOT NULL,  -- 1=FBR_DI, 2=FBR_Tier1, 3=PRA, 4=SRB
    RequestPayload NVARCHAR(MAX) NOT NULL,
    ResponsePayload NVARCHAR(MAX) NULL,
    HttpStatusCode INT NULL,
    Status TINYINT NOT NULL,  -- 1=Pending, 2=Success, 3=Failed
    Irn NVARCHAR(100) NULL,
    ErrorCode NVARCHAR(20) NULL,
    ErrorMessage NVARCHAR(500) NULL,
    SubmittedAtUtc DATETIME2 DEFAULT GETUTCDATE(),
    INDEX IX_FiscalSubmissions_Billing (BillingId),
    INDEX IX_FiscalSubmissions_Status (TenantId, Status)
);

-- Credit notes / returns
CREATE TABLE billing.CreditNotes (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId UNIQUEIDENTIFIER NOT NULL,
    OriginalBillingId UNIQUEIDENTIFIER NOT NULL REFERENCES billing.Billings(Id),
    CreditNoteNumber NVARCHAR(50) NOT NULL,
    CreditNoteDate DATE NOT NULL,
    Reason NVARCHAR(500) NOT NULL,
    TotalAmount DECIMAL(12,2) NOT NULL,
    FiscalStatus TINYINT DEFAULT 0,
    FbrIrn NVARCHAR(100) NULL,
    CreatedByUserId UNIQUEIDENTIFIER NOT NULL,
    CreatedAtUtc DATETIME2 DEFAULT GETUTCDATE(),
    UNIQUE(TenantId, CreditNoteNumber)
);

CREATE TABLE billing.CreditNoteLines (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    CreditNoteId UNIQUEIDENTIFIER NOT NULL REFERENCES billing.CreditNotes(Id),
    OriginalBillingLineId UNIQUEIDENTIFIER NOT NULL REFERENCES billing.BillingLines(Id),
    Quantity INT NOT NULL,
    Amount DECIMAL(12,2) NOT NULL,
    TaxAmount DECIMAL(12,2) NOT NULL
);

-- Outbox for async posting (from MedCounter pattern)
CREATE TABLE outbox.OutboxMessages (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TenantId UNIQUEIDENTIFIER NOT NULL,
    MessageType NVARCHAR(100) NOT NULL,
    Payload NVARCHAR(MAX) NOT NULL,
    Status TINYINT DEFAULT 0,  -- 0=Pending, 1=Processing, 2=Completed, 3=Failed
    Attempts INT DEFAULT 0,
    LastError NVARCHAR(500) NULL,
    CreatedAtUtc DATETIME2 DEFAULT GETUTCDATE(),
    ProcessedAtUtc DATETIME2 NULL,
    INDEX IX_Outbox_Pending (Status, CreatedAtUtc) WHERE Status IN (0, 3)
);
```

### Indexes for Performance

```sql
-- Patient search
CREATE INDEX IX_Patients_TenantCnic ON patient.Patients(TenantId, CnicHash);
CREATE INDEX IX_Patients_TenantName ON patient.Patients(TenantId, Name);

-- Billing queries
CREATE INDEX IX_Billings_TenantDate ON billing.Billings(TenantId, InvoiceDate DESC);
CREATE INDEX IX_Billings_TenantFiscal ON billing.Billings(TenantId, FiscalStatus);
CREATE INDEX IX_Billings_Patient ON billing.Billings(PatientId);

-- Report aggregations
CREATE INDEX IX_BillingLines_ServiceId ON billing.BillingLines(ServiceId) INCLUDE (Amount, TaxAmount);
```

---

## Logging and Observability

### Serilog Configuration (from InvoiceHub pattern)

```json
{
  "Serilog": {
    "MinimumLevel": { "Default": "Information" },
    "WriteTo": [
      { "Name": "Console" },
      { "Name": "Seq", "Args": { "serverUrl": "${SEQ_SERVER_URL}" } }
    ],
    "Enrich": ["FromLogContext", "WithMachineName", "WithThreadId"]
  }
}
```

**Enrichment middleware:**
- `CorrelationIdMiddleware` - TraceId per request
- `TenantContextMiddleware` - TenantId, UserId, OutletId
- **Never log:** CNIC, full patient name, FBR tokens

### Health Checks

```csharp
services.AddHealthChecks()
    .AddSqlServer(connectionString, name: "database")
    .AddUrlGroup(new Uri(fbrGatewayUrl), name: "fbr-gateway")
    .AddUrlGroup(new Uri(praEimsUrl), name: "pra-eims");
```

### Metrics to Track

| Metric | Purpose |
|--------|---------|
| `fiscal_posts_total{rail,status}` | FBR/PRA posting success rate |
| `fiscal_post_duration_seconds` | Posting latency |
| `outbox_pending_count` | Backlog size |
| `billing_created_total{outlet}` | Billing volume |

---

## UI/UX, Design, and Architecture Standards (3 Dec 2026)

This section defines the coding standards, UI/UX patterns, and architecture guidelines to follow — based on InvoiceHub patterns.

### Frontend Architecture (No God Files)

**Feature-based organization:**
```
web/src/
├── app/                      # App shell, routes
├── components/
│   ├── common/               # Reusable (TableExportActions, EmptyState, Pagination)
│   ├── layout/               # Sidebar, Topbar, Shell
│   ├── print/                # Print templates
│   └── ui/                   # Primitives (Button, Card, DateRangePicker)
├── features/
│   └── {feature}/
│       ├── api.ts            # API service + types (single file per feature)
│       ├── CHANGELOG.md      # Per-feature change tracking
│       ├── components/       # Feature UI components (small, single-purpose)
│       ├── lib/              # Business logic, calculations, helpers
│       │   └── {feature}Calculations.ts
│       └── types/            # Feature-specific types
├── hooks/                    # Shared custom hooks
├── lib/
│   ├── api.ts                # Axios instance + interceptors
│   ├── validation/
│   │   ├── fieldLimits.ts    # Synced with backend FieldLimits.cs
│   │   └── schemas.ts        # Zod/Yup schemas
│   ├── dateRangePresets.ts   # Report date presets
│   ├── formatMoney.ts        # PKR formatting
│   └── moneyRounding.ts      # Consistent rounding rules
└── types/                    # Global types
```

**Rules:**
- One component per file (max ~200 lines)
- Extract reusable pieces into `/components/common/`
- Business logic in `lib/` (pure functions, testable)
- API calls in `api.ts` (never in components)
- Types co-located or in `types/`

### State Management and Form Handling

**State management:** React Query (TanStack Query) for server state; Zustand for complex client state (billing draft, outlet context)

```typescript
// Zustand store for billing draft (like MedCounter sale draft)
interface BillingDraftStore {
  lines: BillingLine[];
  patientId: string | null;
  outletId: string;
  addLine: (line: BillingLine) => void;
  removeLine: (index: number) => void;
  setPatient: (patientId: string) => void;
  reset: () => void;
}
```

**Form handling:** React Hook Form + Zod for validation

```typescript
const billingSchema = z.object({
  patientId: z.string().uuid("Select a patient"),
  invoiceDate: z.date().max(new Date(), "Cannot be future date"),
  lines: z.array(billingLineSchema).min(1, "Add at least one service"),
});

const { register, handleSubmit, formState: { errors } } = useForm({
  resolver: zodResolver(billingSchema),
});
```

### API Versioning

All endpoints prefixed with `/api/v1/`. Breaking changes require new version (`/api/v2/`).

```
/api/v1/tenants/{tenantId}/billings
/api/v1/tenants/{tenantId}/patients
/api/v1/tenants/{tenantId}/fiscal/submit
/api/v1/tenants/{tenantId}/reports/billing-ledger
```

### Offline Support (Clinic Desk)

For clinics with unreliable internet:
1. **Local draft storage:** IndexedDB via Dexie.js
2. **Queue fiscal posts:** Mark as `PendingOffline` until online
3. **Sync indicator:** UI shows pending count and last sync time
4. **Conflict resolution:** Server timestamp wins; alert user if fiscal status changed

```typescript
// Offline queue hook
const { isOnline, pendingCount, syncNow } = useOfflineSync();
```

### Receipt Printing

**Thermal printer support (like MedCounter Store Agent):**
- 80mm thermal receipt with FBR QR code
- A4 invoice for formal billing
- Print preview dialog before print

```tsx
<BillingPrintPreview
  billing={billing}
  showQrCode={billing.fbrIrn != null}
  format="thermal" | "a4"
/>
```

### Localization Considerations

| Element | Approach |
|---------|----------|
| **Currency** | Always PKR, right-aligned, 2 decimals |
| **Dates** | `DD MMM YYYY` display, ISO for API |
| **Numbers** | Locale-aware formatting (`en-PK`) |
| **Text** | English UI; Urdu support deferred (Phase 5+) |
| **RTL** | Not required for initial release |

### Per-Feature CHANGELOG Pattern

Every feature folder must have a `CHANGELOG.md`:

```markdown
# Changelog

All notable changes to this module are documented here.
Format based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added
- Patient registration form with CNIC validation

### Changed
- Fee input now accepts decimal values up to 2 places

### Fixed
- Province dropdown now shows all FBR provinces

### Removed
```

### Field Limits and Validation (Synced Frontend/Backend)

**Backend:** `FieldLimits.cs` + `FieldNormalizer.cs` + FluentValidation extension methods

```csharp
public static class FieldLimits
{
    public const int NtnDigits = 7;
    public const int CnicDigits = 13;
    public const int PatientNameMax = 100;
    public const int FeeDecimalPlaces = 2;
    public const decimal MaxFee = 9_999_999.99m;
    public const decimal MinFeeForFbr = 500m; // SRO 428 threshold
    // ...
}

public static IRuleBuilderOptions<T, decimal> MustBeConsultationFee<T>(this IRuleBuilder<T, decimal> rule) =>
    rule.GreaterThanOrEqualTo(0)
        .LessThanOrEqualTo(FieldLimits.MaxFee)
        .WithMessage($"Fee must be between 0 and {FieldLimits.MaxFee:N0}.");
```

**Frontend:** `lib/validation/fieldLimits.ts` (mirror of backend)

```typescript
/** Shared field limits — keep in sync with backend FieldLimits.cs */
export const FIELD_LIMITS = {
  ntnDigits: 7,
  cnicDigits: 13,
  patientNameMax: 100,
  feeDecimalPlaces: 2,
  maxFee: 9_999_999.99,
  minFeeForFbr: 500, // SRO 428 threshold
  // ...
} as const;

export const FORM_HINTS = {
  cnic: "13 digits",
  fee: "Min Rs 500 for FBR",
  province: "Required for tax calculation",
} as const;

export function sanitizeFeeInput(raw: string): string { /* ... */ }
export function sanitizeCnicInput(raw: string): string { /* ... */ }
```

### Input Types and Constraints

| Field | Type | Constraints | Validation |
|-------|------|-------------|------------|
| **Patient CNIC** | text | 13 digits, masked `XXXXX-XXXXXXX-X` | `sanitizeCnicInput`, `formatCnicInput` |
| **Patient NTN** | text | 7-8 chars, letter-first or numeric | `sanitizeNtnInput`, `isValidNtn` |
| **Consultation Fee** | number | 0-9,999,999.99, 2 decimals | `sanitizeFeeInput`, min 500 for FBR |
| **Phone (Pakistan)** | text | Mobile: `03XXXXXXXXX` or landline | `normalizePakistanPhone` |
| **Province** | select | FBR provinces only | `FbrProvinces.IsValid` |
| **Invoice Date** | date | Cannot be future, max 30 days back | Date range validation |

### Date Range Patterns

**Standard presets for reports:**
```typescript
export const DATE_RANGE_PRESETS = [
  { id: "today", label: "Today" },
  { id: "yesterday", label: "Yesterday" },
  { id: "last7", label: "Last 7 days" },
  { id: "last30", label: "Last 30 days" },
  { id: "thisMonth", label: "This month" },
  { id: "lastMonth", label: "Last month" },
];
```

**Usage in reports:**
```tsx
<DateRangePicker
  value={dateRange}
  onChange={setDateRange}
  presets={DATE_RANGE_PRESETS.map(p => ({
    label: p.label,
    range: () => dateRangeFromPreset(p.id),
  }))}
  showClearButton
/>
```

### Report Page Pattern

Every report page follows `ReportPageShell` pattern:

```tsx
<ReportPageShell
  title="FBR Submission Log"
  description="Fiscal posting history for this tenant"
  filters={<ReportFilterBar>...</ReportFilterBar>}
  exportActions={<TableExportActions columns={...} rows={...} />}
>
  <Table containerClassName="max-h-[520px]">
    {/* Table content */}
  </Table>
  <ReportBottomBar page={page} pageSize={pageSize} totalCount={totalCount} />
</ReportPageShell>
```

**Standard report features:**
- Date range filter with presets
- Text search filters (invoice #, patient name)
- Status filter (Posted, Pending, Failed)
- Sortable columns with `SortableTableHead`
- Pagination with configurable page size
- Export to PDF/Excel via `TableExportActions`
- Grand totals in footer

### Money Display and Rounding

```typescript
// Consistent rounding for invoices (2 decimal places)
export function roundInvoiceMoney(value: number): number {
  return Math.round(value * 100) / 100;
}

// Display formatting
export function formatMoney(value: number): string {
  return value.toLocaleString("en-PK", {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

// PKR currency display
<TableCellNumeric>PKR {formatMoney(fee)}</TableCellNumeric>
```

### Component Naming Standards

| Type | Convention | Example |
|------|------------|---------|
| Page | `{Feature}Page.tsx` | `PatientBillingPage.tsx` |
| Dialog | `{Feature}{Action}Dialog.tsx` | `PatientEditDialog.tsx` |
| Form | `{Feature}Form.tsx` or `{Feature}FormFields.tsx` | `PatientFormFields.tsx` |
| Table | `{Feature}Table.tsx` or `{Feature}LinesTable.tsx` | `BillingLinesTable.tsx` |
| Picker | `{Entity}Picker.tsx` | `PatientPicker.tsx` |
| Panel | `{Feature}Panel.tsx` | `BillingSummaryPanel.tsx` |

### Backend Clean Architecture

```
src/
├── MedTax.Domain/           # Entities, value objects, domain events
│   ├── Entities/
│   ├── ValueObjects/
│   └── Events/
├── MedTax.Application/      # Use cases, interfaces, DTOs
│   ├── Abstractions/
│   │   └── Persistence/          # Repository interfaces
│   ├── Billing/                  # Feature handlers
│   ├── Fiscal/                   # FBR integration handlers
│   └── Validation/               # FluentValidation validators
├── MedTax.Infrastructure/   # Implementations
│   ├── Persistence/              # Dapper repositories
│   ├── Fiscal/                   # FBR client, mappers
│   └── Notifications/            # WhatsApp, SMS
└── MedTax.API/              # Controllers, middleware
    ├── Controllers/
    ├── Middleware/
    └── Extensions/
```

### Medical-Specific UI Requirements

**Patient registration:**
- CNIC masked input with validation
- Province dropdown (affects tax calculation)
- Mobile with Pakistan format validation
- Address with district (required for FBR)

**Billing entry:**
- Service/procedure picker
- Fee input with min Rs 500 warning for FBR
- Tax breakdown panel (GST, provincial tax)
- FBR preflight validation before submit

**FBR submission log:**
- Status badges (Posted/Pending/Failed)
- IRN display with QR code
- Error details on failed submissions
- Retry action for failed posts

**Dashboard:**
- Today's billings summary
- FBR posting status (pending/failed count)
- Monthly revenue chart
- Provincial tax breakdown

### Hospital-Specific Reports

| Report | Filters | Columns | Export |
|--------|---------|---------|--------|
| **Billing Ledger** | Date range, patient, status, outlet | Date, Invoice#, Patient, Fee, Tax, Status, IRN | PDF/Excel |
| **FBR Submission Log** | Date range, status | Date, Invoice#, Status, IRN, Error | PDF/Excel |
| **Service-wise Revenue** | Date range, service category | Service, Count, Total Fee, Total Tax | PDF/Excel |
| **Patient-wise Billing** | Date range, patient | Patient, Visit Count, Total Billed, Paid | PDF/Excel |
| **Provincial Tax Summary** | Date range, province | Province, Taxable Amount, Tax Rate, Tax Amount | PDF/Excel |
| **Daily Collection** | Date, outlet | Date, Cash, Card, Credit, Total | PDF/Excel |
| **SRO 428 Compliance** | Date range | Below Rs 500 count, Above Rs 500 count, Posted, Pending | PDF |

**Report views (like InvoiceHub sales report):**
- Normal view (line-by-line)
- Service-wise grouped view (subtotals per service)
- Patient-wise grouped view (subtotals per patient)
- Outlet-wise grouped view (subtotals per outlet)

### Form Input Patterns for Medical

**Patient registration form:**
```
┌─────────────────────────────────────────────────────────────┐
│ Patient Registration                                        │
├─────────────────────────────────────────────────────────────┤
│ Name*         [________________________] Max 100 chars      │
│ CNIC          [_____-_______-_]         13 digits          │
│ Phone         [03XX-XXXXXXX]            Pakistan mobile    │
│ Province*     [Punjab         ▼]        Required for tax   │
│ District*     [Lahore         ▼]        Required for FBR   │
│ Address       [________________________] Optional           │
│                                                             │
│ [Cancel]                                        [Register] │
└─────────────────────────────────────────────────────────────┘
```

**Billing entry form:**
```
┌─────────────────────────────────────────────────────────────┐
│ New Bill                                    Outlet: OPD ▼   │
├─────────────────────────────────────────────────────────────┤
│ Patient*      [Search patient...        🔍]                 │
│ Date          [04 Dec 2026]               Cannot be future │
│                                                             │
│ ┌─────────────────────────────────────────────────────────┐ │
│ │ Service/Item         Qty    Rate      Amount    Tax     │ │
│ ├─────────────────────────────────────────────────────────┤ │
│ │ Consultation         1      1,500     1,500     240     │ │
│ │ X-Ray Chest          1      2,000     2,000     320     │ │
│ │ [+ Add Line]                                            │ │
│ ├─────────────────────────────────────────────────────────┤ │
│ │                      Subtotal         3,500             │ │
│ │                      PRA Tax (16%)       560             │ │
│ │                      Grand Total      4,060             │ │
│ └─────────────────────────────────────────────────────────┘ │
│                                                             │
│ ⚠ Fee >= Rs 500: FBR posting required (SRO 428)            │
│                                                             │
│ [Cancel]              [Save Draft]        [Save & Submit] │
└─────────────────────────────────────────────────────────────┘
```

**FBR preflight validation (before submit):**
- Tenant has valid FBR credentials
- Patient province/district filled
- Service HS codes mapped
- Fee meets threshold (warning if < Rs 500)
- Outlet has POS ID (if Tier-1)
- IP whitelisted (connection test)

### Credit Notes / Returns

**When a billing needs reversal:**
1. Create `CreditNote` linked to original `BillingId`
2. If original was fiscally posted → post credit note to FBR (InvoiceType=3, RefUsin)
3. Update patient balance

```typescript
// Credit note API
POST /api/v1/tenants/{tenantId}/billings/{billingId}/credit-note
{
  "reason": "Service not rendered",
  "lines": [{ "billingLineId": "...", "quantity": 1 }]
}
```

**FBR credit note posting:**
- Same outbox pattern as original billing
- Requires original USIN/IRN reference
- Fiscal status tracked separately

### API Response Envelope

```typescript
// Consistent API response format
type ApiEnvelope<T> = {
  success: boolean;
  data?: T;
  error?: {
    code: string;
    message: string;
    details?: Record<string, string[]>;
  };
};

// Error class
class ApiError extends Error {
  constructor(public code: string, message?: string) {
    super(message ?? code);
    this.name = "ApiError";
  }
}

// Error handling
export function unwrap<T>(promise: Promise<ApiEnvelope<T>>): Promise<T> {
  return promise.then(response => {
    if (!response.success || !response.data) {
      throw new ApiError(response.error?.code ?? "unknown", response.error?.message);
    }
    return response.data;
  });
}
```

### Testing Standards (Phase 5)

**Unit Tests:**
- Calculation functions (`lib/*.test.ts`) - tax calculations, money rounding
- FluentValidation validators - all field limit rules
- FBR payload mappers - golden JSON file comparisons (InvoiceHub pattern)
- Frontend: Vitest for `lib/` functions

**Integration Tests:**
- API endpoints - happy path and error cases
- RLS tenant isolation - `RlsTenantIsolationTests` (MedCounter pattern)
- Database operations - Dapper repositories
- Outbox processing - message dispatch and retry

**Smoke Tests:**
- Critical path: Patient create → Billing create → Fiscal submit → Verify IRN
- Cross-feature: Patient search → Billing history → Report export
- Run on every deployment

**Load Tests (k6):**
```javascript
// k6 script targets
export const options = {
  scenarios: {
    billing_create: { target: 50, duration: '5m' },  // 50 billings/min
    fiscal_submit: { target: 20, duration: '5m' },   // 20 posts/min
    report_generate: { target: 10, duration: '2m' }, // 10 reports/min
  },
  thresholds: {
    http_req_duration: ['p(95)<500'],  // 95% under 500ms
    http_req_failed: ['rate<0.01'],    // <1% errors
  },
};
```

### Security Audit Checklist (Phase 6)

**Authentication & Authorization:**
- [ ] JWT token validation on all protected endpoints
- [ ] Role-based access control (Admin, Doctor, Receptionist, Cashier)
- [ ] Permission checks in service layer (not just controller)
- [ ] Token expiry and refresh flow
- [ ] Password complexity requirements (FluentValidation)

**PHI Protection:**
- [ ] CNIC stored encrypted (AES-256 column encryption)
- [ ] CNIC hashed for search (SHA-256)
- [ ] Patient names masked in logs (`Patient: M***d A**i`)
- [ ] Phone numbers masked in logs
- [ ] No PHI in error messages returned to client

**Tenant Isolation:**
- [ ] RLS policies on all tenant-scoped tables
- [ ] `RlsTenantIsolationTests` - Tenant A cannot read Tenant B data
- [ ] Tenant ID injected via middleware, not URL
- [ ] Cross-tenant API access returns 403/404 (not data)

**API Security:**
- [ ] Input validation on all endpoints (FluentValidation)
- [ ] Parameterized queries (Dapper - no string concatenation)
- [ ] XSS prevention (React escapes by default; validate HTML inputs)
- [ ] CORS configured for allowed origins only
- [ ] Rate limiting on auth endpoints
- [ ] Request size limits

**Credential Storage:**
- [ ] FBR Bearer tokens encrypted at rest (AES-256)
- [ ] PRA/SRB credentials encrypted at rest
- [ ] No credentials in logs (Serilog destructuring rules)
- [ ] No credentials in error responses
- [ ] Secrets in environment variables / Azure Key Vault

**OWASP Top 10 Checklist:**
- [ ] A01: Broken Access Control - RLS + permission checks
- [ ] A02: Cryptographic Failures - TLS, encryption at rest
- [ ] A03: Injection - Parameterized queries
- [ ] A04: Insecure Design - Threat modeling done
- [ ] A05: Security Misconfiguration - Hardened defaults
- [ ] A06: Vulnerable Components - Dependency scanning
- [ ] A07: Auth Failures - Strong password policy
- [ ] A08: Data Integrity - FBR payload signing
- [ ] A09: Logging Failures - Audit trail, no PHI in logs
- [ ] A10: SSRF - No user-controlled URLs in server requests

---

## Performance Requirements

| Operation | Target | Notes |
|-----------|--------|-------|
| **Billing create** | < 200ms | Excluding fiscal post |
| **Fiscal post (FBR)** | < 30s | FBR timeout; async via outbox |
| **Patient search** | < 100ms | Index on CNIC hash, name |
| **Report generation** | < 2s | For 10,000 rows |
| **Page load (SPA)** | < 1.5s | Initial load; lazy routes |

**Scalability targets:**
- 100 concurrent users per tenant
- 10,000 billings/month per tenant
- 50 tenants per database instance (horizontal scaling via sharding later)

---

## Known Gaps / Future Work

Items explicitly deferred from initial release:

| Gap | Reason | Future Phase |
|-----|--------|--------------|
| **Appointment scheduling** | Separate product concern; focus on billing | Phase 5+ |
| **Insurance claims** | Complex; varies by insurer | Phase 5+ |
| **Urdu localization** | English sufficient for initial users | Phase 5+ |
| **Mobile app** | Web responsive first; native later | Phase 6+ |
| **Multi-database sharding** | Single DB sufficient for initial scale | When >50 tenants |
| **SRB/KPRA/BRA integration** | PRA (Punjab) first; others when demand | After PRA stable |
| **IT-POS (SRO 288)** | Draft only; wait for final notification | When finalized |
| **Prescription module** | Linked to billing but separate concern | Phase 5+ |
| **Lab result integration** | LIS systems vary widely | Phase 6+ |
| **Dashboard analytics** | Basic counts first; advanced later | Phase 4 |

---

## Suggested immediate next steps (after plan approval)

### Phase 0 (Research & Documentation)
1. Write **multi-sector compliance matrix** doc under `docs/domain/pakistan-compliance/`.
2. **Register PRA eIMS test account** (Punjab) and document API shape.
3. Schedule **PRAL sandbox spike** for one **hospital B2B goods** line (reuse MedCounter DI) + one **pure service** line (SN009+).
4. Document **IP whitelist strategy** for multi-tenant FBR posting (shared proxy vs per-tenant static IP).

### Phase 1 (Infrastructure)
5. Scaffold `Pakistan.Fiscal.Core` by copying InvoiceHub client/mapper with zero behavior change.
6. Scaffold **tenant infrastructure** by copying MedCounter's `TenantMiddleware`, RLS migrations, outbox pattern.
7. Create **database schema** (SQL migrations) for hospital domain tables.
8. Set up **Serilog + Seq** logging with PHI masking.

### Phase 2 (Frontend Foundation)
9. Create **frontend scaffolding** with feature-based structure, `fieldLimits.ts`, and CHANGELOG template.
10. Define **medical-specific field limits** (patient name, fee thresholds, service codes) in both frontend and backend.
11. Implement **offline queue** infrastructure (IndexedDB + sync indicator).

### Phase 5 (Testing)
12. Write **unit tests** for calculations, validators, and FBR payload mappers.
13. Write **integration tests** for API endpoints and RLS tenant isolation.
14. Create **smoke test suite** for critical paths.
15. Create **k6 load tests** for billing and fiscal posting endpoints.

### Phase 6 (Security Audit)
16. Audit **authentication/authorization** (JWT, roles, permissions).
17. Verify **PHI protection** (CNIC encryption, log masking).
18. Test **RLS tenant isolation** (cross-tenant access attempts).
19. Audit **API security** (input validation, injection prevention).
20. Complete **OWASP Top 10 checklist**.

### Ongoing
21. Keep **InvoiceHub and MedCounter as separate shipped products**; medtax is a **new multi-tenant SaaS product** that shares the fiscal kernel.
22. Track **SRO 288 finalization** and court stay developments.