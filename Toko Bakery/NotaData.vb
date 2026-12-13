Imports System
Imports System.Data
Imports System.Drawing.Printing
Imports System.Globalization
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient

Namespace TokoRotiVB
    ' Data satu pesanan yang dibutuhkan untuk mencetak nota besar maupun struk.
    Friend NotInheritable Class NotaData
        ' ---- Identitas toko di kepala nota & struk (ubah sesuai kebutuhan) ----
        Public Const NamaToko As String = "TOKO ROTI"
        Public Const KeteranganToko As String = "Roti, Kue, Jajan Basah & Jajan Kering"
        Public Const PesanPenutup As String = "Terima kasih atas pesanan Anda!"

        Public Shared ReadOnly IdCulture As CultureInfo = CultureInfo.GetCultureInfo("id-ID")

        Public ReadOnly Property Header As DataRow
        Public ReadOnly Property Items As DataTable
        Public ReadOnly Property SudahBayar As Decimal

        Private Sub New(header As DataRow, items As DataTable, sudahBayar As Decimal)
            Me.Header = header
            Me.Items = items
            Me.SudahBayar = sudahBayar
        End Sub

        ' Nothing jika pesanan tidak ditemukan.
        Public Shared Function Muat(idPesanan As Integer) As NotaData
            Dim header As DataTable = Database.Query(
                "SELECT ps.id_pesanan, ps.tgl_pesan, ps.tgl_kirim, ps.jam_kirim, ps.sumber, ps.total, ps.sisa, " &
                "ps.status_pesanan, ps.status_bayar, ps.catatan, pl.nama, pl.no_hp, " &
                "COALESCE(ps.alamat_pengiriman, pl.alamat_pengiriman) AS alamat " &
                "FROM pesanan ps INNER JOIN pelanggan pl ON pl.id_pelanggan = ps.id_pelanggan " &
                "WHERE ps.id_pesanan = @id",
                New MySqlParameter("@id", idPesanan))
            If header.Rows.Count = 0 Then Return Nothing

            Dim items As DataTable = Database.Query(
                "SELECT COALESCE(pr.nama_produk, '-') AS nama_produk, d.qty, d.harga_satuan, d.subtotal " &
                "FROM detail_pesanan d LEFT JOIN produk pr ON pr.id_produk = d.id_produk " &
                "WHERE d.id_pesanan = @id ORDER BY d.id_detail",
                New MySqlParameter("@id", idPesanan))

            Dim sudahBayar As Decimal = Convert.ToDecimal(Database.Scalar(
                "SELECT COALESCE(SUM(jumlah), 0) FROM pembayaran WHERE id_pesanan = @id",
                New MySqlParameter("@id", idPesanan)))

            Return New NotaData(header.Rows(0), items, sudahBayar)
        End Function

        ' ---- Helper format ----

        Public ReadOnly Property IdPesanan As Integer
            Get
                Return Convert.ToInt32(Header("id_pesanan"))
            End Get
        End Property

        Public ReadOnly Property NoNota As String
            Get
                Return IdPesanan.ToString("D5")
            End Get
        End Property

        Public Function Teks(kolom As String) As String
            Dim v As Object = Header(kolom)
            Return If(v Is Nothing OrElse v Is DBNull.Value, String.Empty, Convert.ToString(v))
        End Function

        Public Function Nilai(kolom As String) As Decimal
            Return Convert.ToDecimal(Header(kolom))
        End Function

        ' Tanggal kirim + jam, atau "-" jika kosong.
        Public Function TanggalKirim(formatTanggal As String) As String
            If Header("tgl_kirim") Is DBNull.Value Then Return "-"
            Dim hasil As String = CDate(Header("tgl_kirim")).ToString(formatTanggal, IdCulture)
            If Header("jam_kirim") IsNot DBNull.Value Then
                hasil &= " " & CType(Header("jam_kirim"), TimeSpan).ToString("hh\:mm")
            End If
            Return hasil
        End Function

        Public Shared Function Angka(nilai As Decimal) As String
            Return nilai.ToString("N0", IdCulture)
        End Function

        Public Shared Function Rupiah(nilai As Decimal) As String
            Return "Rp " & Angka(nilai)
        End Function

        ' Menampilkan pratinjau cetak; tombol printer di jendela pratinjau mencetak ke printer default.
        Public Shared Sub TampilkanPreview(owner As IWin32Window, dokumen As PrintDocument, judul As String, ukuran As Drawing.Size)
            Using dokumen
                Using preview As New PrintPreviewDialog()
                    preview.Document = dokumen
                    preview.Text = judul
                    preview.Size = ukuran
                    preview.StartPosition = FormStartPosition.CenterParent
                    preview.UseAntiAlias = True
                    preview.ShowDialog(owner)
                End Using
            End Using
        End Sub
    End Class
End Namespace
