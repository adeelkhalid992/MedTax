# Changelog

## [Unreleased]

### Added
- Patient registration API client with CNIC helpers
- **Patients** tab: search (name/MR#) + **recent patients** list; `GET /api/v1/patients/recent`
- **Bill** on patient rows — opens Billing with patient prefilled; **Bill now** after registration
- `GET /api/v1/patients/{id}` for ledger **Bill** / MR# drill-down
- **Billing history** — `GET /api/v1/patients/{id}/billings`; **History** on Patients tab with invoice open / Bill again