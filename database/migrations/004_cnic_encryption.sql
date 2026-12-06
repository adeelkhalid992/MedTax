-- CNIC at rest: VARBINARY payload (AES-GCM). Drops legacy plaintext CHAR(13) column.

IF COL_LENGTH('patient.Patients', 'CnicEncrypted') IS NULL
    ALTER TABLE patient.Patients ADD CnicEncrypted VARBINARY(256) NULL;
GO

IF COL_LENGTH('patient.Patients', 'CnicDigits') IS NOT NULL
    ALTER TABLE patient.Patients DROP COLUMN CnicDigits;
GO