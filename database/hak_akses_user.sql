-- =====================================================================
-- Hak akses user database Toko Bakery (MariaDB 10.4 / XAMPP)
-- Jalankan sebagai root SETELAH toko_roti_roti.sql di-import.
--
-- 2 user:
--   owner  (password: owner123)
--   kasir  (password: kasir123)
--
-- Privilege mengikuti pembagian menu di aplikasi, dengan perubahan:
-- Owner TIDAK bisa menghapus data (tombol Hapus tetap ada di aplikasi,
-- tetapi database akan menolak perintahnya).
-- =====================================================================

-- ---------- 1. Bersihkan akun dan role lama ----------
DROP USER IF EXISTS 'owner_toko_roti'@'localhost';
DROP USER IF EXISTS 'kasir_toko_roti'@'localhost';
DROP USER IF EXISTS 'owner'@'localhost';
DROP USER IF EXISTS 'kasir'@'localhost';
DROP ROLE IF EXISTS role_owner_toko;
DROP ROLE IF EXISTS role_kasir_toko;

-- ---------- 2. User OWNER ----------
CREATE USER 'owner'@'localhost' IDENTIFIED BY 'owner123';

-- Data master: lihat, tambah, ubah. Tidak ada DELETE.
GRANT SELECT, INSERT, UPDATE ON toko_roti_roti.produk TO 'owner'@'localhost';
GRANT SELECT, INSERT, UPDATE ON toko_roti_roti.bundle TO 'owner'@'localhost';
-- Hapus pelanggan di aplikasi = UPDATE is_deleted = 1 (soft delete),
-- jadi kolom is_deleted sengaja TIDAK diberi hak UPDATE.
GRANT SELECT, INSERT,
      UPDATE (nama, kontak, alamat, tipe, alamat_pengiriman, email, no_hp, termin_hari)
      ON toko_roti_roti.pelanggan TO 'owner'@'localhost';
-- DELETE di detail_bundle hanya agar "Ubah Paket" tetap jalan
-- (aplikasi menghapus lalu menulis ulang isi paket). "Hapus Paket"
-- tetap gagal karena DELETE pada tabel bundle ditolak, dan seluruh
-- transaksinya dibatalkan (isi paket tidak ikut terhapus).
GRANT SELECT, INSERT, DELETE ON toko_roti_roti.detail_bundle TO 'owner'@'localhost';

-- Nota (ubah status pesanan), Laporan, Dashboard: hanya baca + status.
GRANT SELECT, UPDATE (status_pesanan) ON toko_roti_roti.pesanan TO 'owner'@'localhost';
GRANT SELECT ON toko_roti_roti.detail_pesanan   TO 'owner'@'localhost';
GRANT SELECT ON toko_roti_roti.pembayaran       TO 'owner'@'localhost';
GRANT SELECT ON toko_roti_roti.karyawan         TO 'owner'@'localhost';
GRANT SELECT ON toko_roti_roti.v_nota           TO 'owner'@'localhost';
GRANT SELECT ON toko_roti_roti.v_nota_transaksi TO 'owner'@'localhost';

-- ---------- 3. User KASIR ----------
CREATE USER 'kasir'@'localhost' IDENTIFIED BY 'kasir123';

-- Data master: lihat dan tambah saja.
GRANT SELECT, INSERT ON toko_roti_roti.pelanggan     TO 'kasir'@'localhost';
GRANT SELECT, INSERT ON toko_roti_roti.produk        TO 'kasir'@'localhost';
GRANT SELECT, INSERT ON toko_roti_roti.bundle        TO 'kasir'@'localhost';
GRANT SELECT, INSERT ON toko_roti_roti.detail_bundle TO 'kasir'@'localhost';

-- Transaksi: pemesanan, pembayaran, nota.
GRANT SELECT, INSERT, UPDATE ON toko_roti_roti.pesanan TO 'kasir'@'localhost';
GRANT SELECT, INSERT ON toko_roti_roti.detail_pesanan  TO 'kasir'@'localhost';
GRANT SELECT, INSERT ON toko_roti_roti.pembayaran      TO 'kasir'@'localhost';
GRANT SELECT ON toko_roti_roti.karyawan         TO 'kasir'@'localhost';
GRANT SELECT ON toko_roti_roti.v_nota           TO 'kasir'@'localhost';
GRANT SELECT ON toko_roti_roti.v_nota_transaksi TO 'kasir'@'localhost';

FLUSH PRIVILEGES;
