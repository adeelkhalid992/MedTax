-- Pakistan provinces & districts (pbs-2023)
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'ref') EXEC('CREATE SCHEMA ref');
GO

IF OBJECT_ID(N'ref.Provinces', N'U') IS NULL
BEGIN
  CREATE TABLE ref.Provinces (
    Id TINYINT NOT NULL PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE,
    SortOrder SMALLINT NOT NULL
  );
END
GO

IF OBJECT_ID(N'ref.Districts', N'U') IS NULL
BEGIN
  CREATE TABLE ref.Districts (
    Id SMALLINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ProvinceId TINYINT NOT NULL REFERENCES ref.Provinces(Id),
    Name NVARCHAR(100) NOT NULL,
    SortOrder SMALLINT NOT NULL,
    CONSTRAINT UQ_District_ProvinceName UNIQUE (ProvinceId, Name)
  );
END
GO

IF NOT EXISTS (SELECT 1 FROM ref.Provinces WHERE Name = N'Punjab')
  INSERT INTO ref.Provinces (Id, Name, SortOrder) VALUES (1, N'Punjab', 1);
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Attock')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Attock', 1 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Bahawalnagar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Bahawalnagar', 2 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Bahawalpur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Bahawalpur', 3 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Bhakkar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Bhakkar', 4 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Chakwal')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Chakwal', 5 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Chiniot')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Chiniot', 6 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Dera Ghazi Khan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Dera Ghazi Khan', 7 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Faisalabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Faisalabad', 8 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Gujranwala')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Gujranwala', 9 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Gujrat')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Gujrat', 10 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Hafizabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Hafizabad', 11 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Jhang')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Jhang', 12 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Jhelum')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Jhelum', 13 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Kasur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kasur', 14 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Khanewal')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Khanewal', 15 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Khushab')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Khushab', 16 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Kot Addu')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kot Addu', 17 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Lahore')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Lahore', 18 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Layyah')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Layyah', 19 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Lodhran')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Lodhran', 20 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Mandi Bahauddin')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Mandi Bahauddin', 21 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Mianwali')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Mianwali', 22 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Multan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Multan', 23 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Murree')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Murree', 24 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Muzaffargarh')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Muzaffargarh', 25 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Nankana Sahib')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Nankana Sahib', 26 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Narowal')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Narowal', 27 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Okara')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Okara', 28 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Pakpattan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Pakpattan', 29 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Rahim Yar Khan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Rahim Yar Khan', 30 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Rajanpur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Rajanpur', 31 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Rawalpindi')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Rawalpindi', 32 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Sahiwal')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sahiwal', 33 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Sargodha')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sargodha', 34 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Sheikhupura')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sheikhupura', 35 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Sialkot')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sialkot', 36 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Talagang')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Talagang', 37 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Taunsa')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Taunsa', 38 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Toba Tek Singh')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Toba Tek Singh', 39 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Vehari')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Vehari', 40 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Punjab' AND d.Name = N'Wazirabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Wazirabad', 41 FROM ref.Provinces WHERE Name = N'Punjab';
IF NOT EXISTS (SELECT 1 FROM ref.Provinces WHERE Name = N'Sindh')
  INSERT INTO ref.Provinces (Id, Name, SortOrder) VALUES (2, N'Sindh', 2);
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Badin')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Badin', 1 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Dadu')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Dadu', 2 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Ghotki')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Ghotki', 3 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Hyderabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Hyderabad', 4 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Jacobabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Jacobabad', 5 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Jamshoro')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Jamshoro', 6 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Karachi Central')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Karachi Central', 7 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Karachi East')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Karachi East', 8 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Karachi South')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Karachi South', 9 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Karachi West')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Karachi West', 10 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Keamari')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Keamari', 11 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Korangi')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Korangi', 12 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Kashmore')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kashmore', 13 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Khairpur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Khairpur', 14 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Larkana')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Larkana', 15 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Malir')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Malir', 16 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Matiari')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Matiari', 17 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Mirpur Khas')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Mirpur Khas', 18 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Naushahro Feroze')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Naushahro Feroze', 19 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Qambar Shahdadkot')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Qambar Shahdadkot', 20 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Sanghar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sanghar', 21 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Shaheed Benazirabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Shaheed Benazirabad', 22 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Shikarpur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Shikarpur', 23 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Sujawal')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sujawal', 24 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Sukkur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sukkur', 25 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Tando Allahyar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Tando Allahyar', 26 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Tando Muhammad Khan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Tando Muhammad Khan', 27 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Tharparkar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Tharparkar', 28 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Thatta')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Thatta', 29 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Sindh' AND d.Name = N'Umerkot')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Umerkot', 30 FROM ref.Provinces WHERE Name = N'Sindh';
IF NOT EXISTS (SELECT 1 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa')
  INSERT INTO ref.Provinces (Id, Name, SortOrder) VALUES (3, N'Khyber Pakhtunkhwa', 3);
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Abbottabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Abbottabad', 1 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Allai')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Allai', 2 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Bajaur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Bajaur', 3 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Bannu')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Bannu', 4 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Battagram')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Battagram', 5 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Buner')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Buner', 6 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Charsadda')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Charsadda', 7 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Dera Ismail Khan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Dera Ismail Khan', 8 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Hangu')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Hangu', 9 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Haripur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Haripur', 10 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Karak')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Karak', 11 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Khyber')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Khyber', 12 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Kohat')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kohat', 13 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Kolai Palas')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kolai Palas', 14 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Kurram')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kurram', 15 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Lakki Marwat')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Lakki Marwat', 16 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Lower Chitral')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Lower Chitral', 17 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Lower Dir')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Lower Dir', 18 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Lower Kohistan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Lower Kohistan', 19 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Lower South Waziristan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Lower South Waziristan', 20 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Malakand')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Malakand', 21 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Mansehra')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Mansehra', 22 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Mardan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Mardan', 23 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Mohmand')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Mohmand', 24 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'North Waziristan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'North Waziristan', 25 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Nowshera')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Nowshera', 26 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Orakzai')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Orakzai', 27 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Peshawar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Peshawar', 28 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Shangla')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Shangla', 29 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Swabi')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Swabi', 30 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Swat')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Swat', 31 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Tank')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Tank', 32 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Torghar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Torghar', 33 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Upper Chitral')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Upper Chitral', 34 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Upper Dir')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Upper Dir', 35 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Upper Kohistan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Upper Kohistan', 36 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Khyber Pakhtunkhwa' AND d.Name = N'Upper South Waziristan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Upper South Waziristan', 37 FROM ref.Provinces WHERE Name = N'Khyber Pakhtunkhwa';
IF NOT EXISTS (SELECT 1 FROM ref.Provinces WHERE Name = N'Balochistan')
  INSERT INTO ref.Provinces (Id, Name, SortOrder) VALUES (4, N'Balochistan', 4);
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Awaran')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Awaran', 1 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Barkhan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Barkhan', 2 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Chagai')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Chagai', 3 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Chaman')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Chaman', 4 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Dera Bugti')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Dera Bugti', 5 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Duki')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Duki', 6 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Gwadar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Gwadar', 7 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Harnai')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Harnai', 8 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Hub')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Hub', 9 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Jafarabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Jafarabad', 10 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Jhal Magsi')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Jhal Magsi', 11 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Kachhi')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kachhi', 12 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Kalat')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kalat', 13 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Kech')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kech', 14 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Kharan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kharan', 15 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Khuzdar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Khuzdar', 16 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Killa Abdullah')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Killa Abdullah', 17 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Killa Saifullah')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Killa Saifullah', 18 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Kohlu')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kohlu', 19 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Lasbela')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Lasbela', 20 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Loralai')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Loralai', 21 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Mastung')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Mastung', 22 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Musakhel')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Musakhel', 23 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Nasirabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Nasirabad', 24 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Nushki')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Nushki', 25 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Panjgur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Panjgur', 26 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Pishin')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Pishin', 27 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Quetta')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Quetta', 28 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Sherani')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sherani', 29 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Sibi')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sibi', 30 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Sohbatpur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sohbatpur', 31 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Surab')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Surab', 32 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Taftan')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Taftan', 33 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Usta Muhammad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Usta Muhammad', 34 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Washuk')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Washuk', 35 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Zhob')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Zhob', 36 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Balochistan' AND d.Name = N'Ziarat')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Ziarat', 37 FROM ref.Provinces WHERE Name = N'Balochistan';
IF NOT EXISTS (SELECT 1 FROM ref.Provinces WHERE Name = N'Islamabad Capital Territory')
  INSERT INTO ref.Provinces (Id, Name, SortOrder) VALUES (5, N'Islamabad Capital Territory', 5);
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Islamabad Capital Territory' AND d.Name = N'Islamabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Islamabad', 1 FROM ref.Provinces WHERE Name = N'Islamabad Capital Territory';
IF NOT EXISTS (SELECT 1 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir')
  INSERT INTO ref.Provinces (Id, Name, SortOrder) VALUES (6, N'Azad Jammu & Kashmir', 6);
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Azad Jammu & Kashmir' AND d.Name = N'Bagh')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Bagh', 1 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Azad Jammu & Kashmir' AND d.Name = N'Bhimber')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Bhimber', 2 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Azad Jammu & Kashmir' AND d.Name = N'Hattian Bala')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Hattian Bala', 3 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Azad Jammu & Kashmir' AND d.Name = N'Haveli')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Haveli', 4 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Azad Jammu & Kashmir' AND d.Name = N'Kotli')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kotli', 5 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Azad Jammu & Kashmir' AND d.Name = N'Mirpur')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Mirpur', 6 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Azad Jammu & Kashmir' AND d.Name = N'Muzaffarabad')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Muzaffarabad', 7 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Azad Jammu & Kashmir' AND d.Name = N'Neelum')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Neelum', 8 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Azad Jammu & Kashmir' AND d.Name = N'Poonch')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Poonch', 9 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Azad Jammu & Kashmir' AND d.Name = N'Sudhnati')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Sudhnati', 10 FROM ref.Provinces WHERE Name = N'Azad Jammu & Kashmir';
IF NOT EXISTS (SELECT 1 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan')
  INSERT INTO ref.Provinces (Id, Name, SortOrder) VALUES (7, N'Gilgit-Baltistan', 7);
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Gilgit-Baltistan' AND d.Name = N'Astore')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Astore', 1 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Gilgit-Baltistan' AND d.Name = N'Diamer')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Diamer', 2 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Gilgit-Baltistan' AND d.Name = N'Ghanche')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Ghanche', 3 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Gilgit-Baltistan' AND d.Name = N'Ghizer')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Ghizer', 4 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Gilgit-Baltistan' AND d.Name = N'Gilgit')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Gilgit', 5 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Gilgit-Baltistan' AND d.Name = N'Hunza')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Hunza', 6 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Gilgit-Baltistan' AND d.Name = N'Kharmang')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Kharmang', 7 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Gilgit-Baltistan' AND d.Name = N'Nagar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Nagar', 8 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Gilgit-Baltistan' AND d.Name = N'Shigar')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Shigar', 9 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan';
IF NOT EXISTS (SELECT 1 FROM ref.Districts d INNER JOIN ref.Provinces pr ON d.ProvinceId = pr.Id WHERE pr.Name = N'Gilgit-Baltistan' AND d.Name = N'Skardu')
  INSERT INTO ref.Districts (ProvinceId, Name, SortOrder) SELECT Id, N'Skardu', 10 FROM ref.Provinces WHERE Name = N'Gilgit-Baltistan';
GO
