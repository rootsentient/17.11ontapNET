-- Chạy trong SSMS / Azure Data Studio
IF DB_ID('SalesDB') IS NULL CREATE DATABASE SalesDB;
GO
USE SalesDB;
GO
IF OBJECT_ID('dbo.NhanVien','U') IS NULL
CREATE TABLE NhanVien(
    MaNV int IDENTITY(1,1) PRIMARY KEY,
    TenNV nvarchar(100) NOT NULL,
    SoDienThoai varchar(15) NULL,
    ChucVu nvarchar(50) NULL);
IF OBJECT_ID('dbo.KhachHang','U') IS NULL
CREATE TABLE KhachHang(
    MaKH int IDENTITY(1,1) PRIMARY KEY,
    TenKH nvarchar(100) NOT NULL,
    DienThoai varchar(15) NULL,
    DiemTichLuy int NOT NULL DEFAULT 0);
IF OBJECT_ID('dbo.SanPham','U') IS NULL
CREATE TABLE SanPham(
    MaSP varchar(20) PRIMARY KEY,
    TenSP nvarchar(150) NOT NULL,
    GiaBan decimal(18,2) NOT NULL CHECK (GiaBan > 0),
    SoLuongTon int NOT NULL CHECK (SoLuongTon >= 0));
IF OBJECT_ID('dbo.HoaDon','U') IS NULL
CREATE TABLE HoaDon(
    MaHD int IDENTITY(1,1) PRIMARY KEY,
    NgayLap datetime NOT NULL DEFAULT GETDATE(),
    MaNV int NOT NULL REFERENCES NhanVien(MaNV),
    MaKH int NULL REFERENCES KhachHang(MaKH),
    TongTien decimal(18,2) NOT NULL DEFAULT 0);
IF OBJECT_ID('dbo.ChiTietHoaDon','U') IS NULL
CREATE TABLE ChiTietHoaDon(
    MaHD int NOT NULL REFERENCES HoaDon(MaHD),
    MaSP varchar(20) NOT NULL REFERENCES SanPham(MaSP),
    SoLuong int NOT NULL CHECK (SoLuong > 0),
    DonGia decimal(18,2) NOT NULL,
    PRIMARY KEY (MaHD, MaSP));
GO
-- UNIQUE cho cột cho phép NULL: dùng filtered index để nhiều dòng NULL vẫn hợp lệ
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_NhanVien_SDT')
    CREATE UNIQUE INDEX UX_NhanVien_SDT ON NhanVien(SoDienThoai) WHERE SoDienThoai IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_KhachHang_DT')
    CREATE UNIQUE INDEX UX_KhachHang_DT ON KhachHang(DienThoai) WHERE DienThoai IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM NhanVien)
    INSERT NhanVien(TenNV, SoDienThoai, ChucVu) VALUES (N'Nguyễn Văn An','0901000001',N'Thu ngân'),(N'Trần Thị Bình','0901000002',N'Quản lý');
IF NOT EXISTS (SELECT 1 FROM KhachHang)
    INSERT KhachHang(TenKH, DienThoai) VALUES (N'Lê Minh Cường','0912000001'),(N'Phạm Thu Dung','0912000002');
IF NOT EXISTS (SELECT 1 FROM SanPham)
    INSERT SanPham(MaSP, TenSP, GiaBan, SoLuongTon) VALUES
    ('SP001',N'Sữa tươi 1L',32000,100),('SP002',N'Mì gói Hảo Hảo',4500,500),('SP003',N'Nước suối 500ml',6000,300),
    ('SP004',N'Dầu ăn 1L',58000,60),('SP005',N'Gạo ST25 5kg',145000,40),('SP006',N'Bánh quy bơ',27000,80);
GO
