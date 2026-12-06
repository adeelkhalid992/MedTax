# Rollback

SQL migrations live in `database/migrations/`. Apply manually or via your release process before deploy.

For failed releases:

1. Restore `MedTax_Staging` from infrastructure backups.
2. Run `rollback.sh` with the previous `IMAGE_TAG`.