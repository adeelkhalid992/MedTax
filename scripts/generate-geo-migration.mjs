import { readFileSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(dirname(fileURLToPath(import.meta.url)), "..");
// Dev mirror only — authoritative seed is database/migrations/013_pakistan_geo_reference.sql
const data = JSON.parse(
  readFileSync(
    join(root, "src/Pakistan.Fiscal.Core/Reference/pakistan-provinces-districts.json"),
    "utf8",
  ),
);

const esc = (s) => s.replace(/'/g, "''");

let sql = `-- Pakistan provinces & districts (${data.version})\r\n`;
sql += `IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'ref') EXEC('CREATE SCHEMA ref');\r\nGO\r\n\r\n`;
sql += `IF OBJECT_ID(N'ref.Provinces', N'U') IS NULL\r\n`;
sql += `BEGIN\r\n`;
sql += `  CREATE TABLE ref.Provinces (\r\n`;
sql += `    Id TINYINT NOT NULL PRIMARY KEY,\r\n`;
sql += `    Name NVARCHAR(100) NOT NULL UNIQUE,\r\n`;
sql += `    SortOrder SMALLINT NOT NULL\r\n`;
sql += `  );\r\n`;
sql += `END\r\nGO\r\n\r\n`;
sql += `IF OBJECT_ID(N'ref.Districts', N'U') IS NULL\r\n`;
sql += `BEGIN\r\n`;
sql += `  CREATE TABLE ref.Districts (\r\n`;
sql += `    Id SMALLINT IDENTITY(1,1) NOT NULL PRIMARY KEY,\r\n`;
sql += `    ProvinceId TINYINT NOT NULL REFERENCES ref.Provinces(Id),\r\n`;
sql += `    Name NVARCHAR(100) NOT NULL,\r\n`;
sql += `    SortOrder SMALLINT NOT NULL,\r\n`;
sql += `    CONSTRAINT UQ_District_ProvinceName UNIQUE (ProvinceId, Name)\r\n`;
sql += `  );\r\n`;
sql += `END\r\nGO\r\n\r\n`;

let provinceId = 1;
for (const p of data.provinces) {
  sql += `IF NOT EXISTS (SELECT 1 FROM ref.Provinces WHERE Name = N'${esc(p.name)}')\r\n`;
  sql += `  INSERT INTO ref.Provinces (Id, Name, SortOrder) VALUES (${provinceId}, N'${esc(p.name)}', ${provinceId});\r\n`;
  let districtSort = 1;
  for (const d of p.districts) {
    sql += `IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'${esc(p.name)}' AND d.Name = N'${esc(d)}')\r\n`;
    sql += `  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'${esc(d)}', ${districtSort} FROM ref.Provinces WHERE Name = N'${esc(p.name)}';\r\n`;
    districtSort += 1;
  }
  provinceId += 1;
}

sql += `GO\r\n`;

const out = join(root, "database/migrations/013_pakistan_geo_reference.sql");
writeFileSync(out, sql, "utf8");
console.log(`Wrote ${out}`);