# FBR multi-sector compliance matrix (MedTax)

**Last updated:** 4 December 2026  
**Domains:** Wholesale (InvoiceHub), Pharmacy (MedCounter), Clinic, Hospital/Lab

## Legend

| Status | Meaning |
|--------|---------|
| **FINAL** | Legally enforceable |
| **DRAFT** | Not enforceable until final SRO / General Order |
| **PROV** | Provincial authority (separate from FBR gateway) |

## Matrix

| Domain | Mandate | Legal basis | Status | Threshold / who | Integration | Product |
|--------|---------|-------------|--------|-----------------|-------------|---------|
| Wholesale | Sales Tax DI v1.12 | SRO 709/2025; Ch. XIV | FINAL | Registered persons | `gw.fbr.gov.pk` POST DI | InvoiceHub |
| Pharmacy retail | Tier-1 POS + DI B2B | SRO 2071; SRO 709 | FINAL | Tier-1 outlets; B2B panels | Tier-1 + DI | MedCounter |
| Clinic (doctor) | Income Tax POS | **SRO 428(I)/2024** | FINAL | Fee ≥ Rs 500 | FBR POS / integrator | MedTax |
| Clinic | Sales Tax DI | SRO 709/2025 | FINAL | If ST-registered | DI v1.12 | MedTax |
| Clinic | Punjab services tax | PRA Act; schedule | FINAL | Consultation > Rs 1,500; turnover > Rs 10M → eIMS | eIMS (PRA) | MedTax Phase 2+ |
| Hospital / lab | Income Tax POS | **SRO 428(I)/2024** Sch. 7 | FINAL | No Rs 500 exclusion (labs/hospitals) | FBR POS / DI | MedTax |
| Hospital | Provincial bed tax | PRA | FINAL | Bed > Rs 6,000/day | eIMS | MedTax Phase 2+ |
| Sindh clinic/hospital | SRB medical services | Circular 07/2024 | FINAL | Per SRB schedule | SRB portal | Future |
| Draft IT expansion | SRO 288(I)/2026 | Ch. VIIA (proposed) | DRAFT | TBD | Monitor only | — |

## Rails per transaction (MedTax rules)

| Line type | Federal (FBR) | Punjab (PRA) | Notes |
|-----------|---------------|--------------|--------|
| Consultation ≥ 500 | SRO 428 (IT-POS or DI per registration) | Tax if > Rs 1,500 | Do not double-post same economic event |
| Lab service (hospital) | SRO 428 (no min fee) | Per schedule | Composite bill may split mappers |
| Goods (pharmacy wing) | DI / Tier-1 | N/A on goods GST path | Use goods mapper |
| Fee < 500 (doctor only) | Excluded SRO 428 Sch. 6 | PRA may still apply if > Rs 1,500 | Internal invoice only |

## Sandbox scenarios

| Scenario | Use |
|----------|-----|
| SN001–SN008 | Goods (InvoiceHub) |
| SN009–SN025 | Services / manufacturing (hospital spike) |
| Tier-1 sandbox | MedCounter pattern |

## Decision log

| Date | Decision |
|------|----------|
| 2026-12-03 | Multi-tenant SaaS; all provinces in roadmap; PRA after FBR core |
| 2026-12-04 | Primary enforceable clinic driver = SRO 428, not SRO 288 draft |