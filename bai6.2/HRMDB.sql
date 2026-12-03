IF DB_ID('HRMDB') IS NULL CREATE DATABASE HRMDB;
GO
USE HRMDB;
GO
IF OBJECT_ID('dbo.PhongBan','U') IS NULL
CREATE TABLE PhongBan(
    MaPB int IDENTITY(1,1) PRIMARY KEY,
    TenPB nvarchar(100) NOT NULL,
    Mota nvarchar(255) NULL);
IF OBJECT_ID('dbo.NhanVien','U') IS NULL
CREATE TABLE NhanVien(
    MaNV int IDENTITY(1,1) PRIMARY KEY,
    HoTen nvarchar(100) NOT NULL,
    NgaySinh datetime NULL,
    CCCD varchar(20) NULL,
    MaPB int NOT NULL REFERENCES PhongBan(MaPB),
    LuongCoBan decimal(18,2) NOT NULL CHECK (LuongCoBan > 0),
    HeSoLuong float NOT NULL DEFAULT 1.0);
-- Bảng chấm công: thêm DaChot (khóa dữ liệu sau khi chốt lương) và UNIQUE(MaNV, ThangNam)
IF OBJECT_ID('dbo.BangChamCong','U') IS NULL
CREATE TABLE BangChamCong(
    MaCong int IDENTITY(1,1) PRIMARY KEY,
    MaNV int NOT NULL REFERENCES NhanVien(MaNV),
    ThangNam varchar(7) NOT NULL,            -- 'MM/yyyy', ví dụ '11/2026'
    SoNgayCong float NOT NULL DEFAULT 0 CHECK (SoNgayCong >= 0 AND SoNgayCong <= 31),
    SoGioOT float NOT NULL DEFAULT 0 CHECK (SoGioOT >= 0),
    DaChot bit NOT NULL DEFAULT 0,
    CONSTRAINT UQ_ChamCong UNIQUE (MaNV, ThangNam));
-- Đề ghi cả MaLuong (Identity) lẫn PK (MaNV, ThangNam): giữ PK ghép, MaLuong là identity + UNIQUE
IF OBJECT_ID('dbo.BangLuong','U') IS NULL
CREATE TABLE BangLuong(
    MaLuong int IDENTITY(1,1) NOT NULL,
    MaNV int NOT NULL REFERENCES NhanVien(MaNV),
    ThangNam varchar(7) NOT NULL,
    ThucLinh decimal(18,2) NOT NULL,
    CONSTRAINT PK_BangLuong PRIMARY KEY (MaNV, ThangNam),
    CONSTRAINT UQ_BangLuong_MaLuong UNIQUE (MaLuong));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_NhanVien_CCCD')
    CREATE UNIQUE INDEX UX_NhanVien_CCCD ON NhanVien(CCCD) WHERE CCCD IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM PhongBan)
    INSERT PhongBan(TenPB, Mota) VALUES (N'Kỹ thuật',N'Phát triển phần mềm'),(N'Nhân sự',N'Tuyển dụng & đào tạo'),(N'Kế toán',N'Tài chính - kế toán');
IF NOT EXISTS (SELECT 1 FROM NhanVien)
    INSERT NhanVien(HoTen, NgaySinh, CCCD, MaPB, LuongCoBan, HeSoLuong) VALUES
    (N'Nguyễn Văn An','1998-03-12','001098000001',1,15000000,1.2),
    (N'Trần Thị Bình','1995-07-25','001095000002',2,12000000,1.0),
    (N'Lê Minh Cường','1992-11-02','001092000003',3,13000000,1.1),
    (N'Phạm Thu Dung','2000-01-30','001200000004',1,10000000,1.0);
GO
