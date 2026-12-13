Imports System
Imports System.Collections.Generic
Imports System.Data
Imports System.Drawing
Imports System.Drawing.Printing
Imports System.Windows.Forms

Namespace TokoRotiVB
    ' Struk kecil ala kasir supermarket untuk printer thermal (kertas gulung 80 mm atau 58 mm).
    ' Pakai: StrukPrinter.TampilkanPreview(Me, idPesanan, 80)
    Friend NotInheritable Class StrukPrinter
        ' Satu baris struk: teks kiri + teks kanan (rata kanan), atau teks di tengah.
        Private Class BarisStruk
            Public Kiri As String = ""
            Public Kanan As String = ""
            Public Tengah As Boolean
            Public Tebal As Boolean
            Public Besar As Boolean
        End Class

        Private Const MarginSamping As Integer = 12   ' 1/100 inci (~3 mm)
        Private Const MarginAtas As Integer = 10
        Private Const MarginBawah As Integer = 40      ' ruang sobek kertas

        Private ReadOnly _baris As New List(Of BarisStruk)
        Private ReadOnly _ukuranFont As Single
        Private ReadOnly _kolom As Integer             ' jumlah karakter per baris

        Private Sub New(lebarKertasMm As Integer)
            ' Font Consolas: lebar tiap karakter ~0,55 x ukuran font; dibulatkan ke atas (0,57)
            ' karena GDI+ menambah sedikit ruang di kiri-kanan teks.
            _ukuranFont = If(lebarKertasMm <= 58, 7.0F, 8.0F)
            Dim lebarCetak As Single = MmKeInci100(lebarKertasMm) - 2 * MarginSamping
            Dim lebarKarakter As Single = _ukuranFont / 72.0F * 100.0F * 0.57F
            _kolom = CInt(Math.Floor(lebarCetak / lebarKarakter)) - 1
        End Sub

        Private Shared Function MmKeInci100(mm As Integer) As Integer
            Return CInt(Math.Round(mm / 25.4 * 100))
        End Function

        ' ------------------------------------------------------------------
        ' API untuk form
        ' ------------------------------------------------------------------

        Public Shared Sub TampilkanPreview(owner As IWin32Window, idPesanan As Integer, lebarKertasMm As Integer)
            Dim dokumen As PrintDocument = BuatDokumen(idPesanan, lebarKertasMm)
            If dokumen Is Nothing Then
                MessageBox.Show(owner, "Nota #" & idPesanan.ToString() & " tidak ditemukan.", "Cetak Struk", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            NotaData.TampilkanPreview(owner, dokumen,
                                      "Pratinjau Struk " & lebarKertasMm.ToString() & " mm - Nota #" & idPesanan.ToString("D5"),
                                      New Size(520, 900))
        End Sub

        ' Nothing jika pesanan tidak ada.
        Public Shared Function BuatDokumen(idPesanan As Integer, lebarKertasMm As Integer) As PrintDocument
            Dim data As NotaData = NotaData.Muat(idPesanan)
            If data Is Nothing Then Return Nothing

            Dim struk As New StrukPrinter(lebarKertasMm)
            struk.SusunBaris(data)

            ' Kertas gulung: tinggi kertas mengikuti jumlah baris struk.
            Dim tinggiBaris As Single
            Using f As New Font("Consolas", struk._ukuranFont)
                tinggiBaris = f.GetHeight(100)   ' 100 dpi = satuan 1/100 inci
            End Using
            Dim tinggiIsi As Single = 0
            For Each b In struk._baris
                tinggiIsi += If(b.Besar, tinggiBaris * 1.5F, tinggiBaris)
            Next

            Dim lebar As Integer = MmKeInci100(lebarKertasMm)
            Dim tinggi As Integer = CInt(Math.Ceiling(tinggiIsi)) + MarginAtas + MarginBawah

            Dim dokumen As New PrintDocument()
            dokumen.DocumentName = "Struk " & data.NoNota
            dokumen.DefaultPageSettings.PaperSize = New PaperSize("Struk " & lebarKertasMm.ToString() & " mm", lebar, tinggi)
            dokumen.DefaultPageSettings.Margins = New Margins(MarginSamping, MarginSamping, MarginAtas, MarginBawah)
            AddHandler dokumen.PrintPage, AddressOf struk.Cetak
            Return dokumen
        End Function

        ' ------------------------------------------------------------------
        ' Menyusun isi struk (teks per baris)
        ' ------------------------------------------------------------------

        Private Sub Tambah(kiri As String, Optional kanan As String = "", Optional tebal As Boolean = False)
            _baris.Add(New BarisStruk With {.Kiri = kiri, .Kanan = kanan, .Tebal = tebal})
        End Sub

        Private Sub TambahTengah(teks As String, Optional tebal As Boolean = False, Optional besar As Boolean = False)
            For Each potong In Bungkus(teks, If(besar, _kolom * 2 \ 3, _kolom))
                _baris.Add(New BarisStruk With {.Kiri = potong, .Tengah = True, .Tebal = tebal, .Besar = besar})
            Next
        End Sub

        Private Sub Garis(Optional karakter As Char = "-"c)
            Tambah(New String(karakter, _kolom))
        End Sub

        ' "Label    : isi", isi dipotong ke baris berikutnya jika terlalu panjang.
        Private Sub TambahLabel(label As String, isi As String)
            Const LebarLabel As Integer = 10
            Dim awalan As String = label.PadRight(LebarLabel - 2) & ": "
            Dim potongan = Bungkus(isi, _kolom - LebarLabel)
            For i = 0 To potongan.Count - 1
                Tambah(If(i = 0, awalan, New String(" "c, LebarLabel)) & potongan(i))
            Next
        End Sub

        ' Memotong teks per kata supaya tidak melebihi lebar baris.
        Private Shared Function Bungkus(teks As String, lebar As Integer) As List(Of String)
            Dim hasil As New List(Of String)
            Dim sekarang As String = ""
            For Each kata In teks.Split(" "c)
                Dim k As String = kata
                While k.Length > lebar     ' kata yang sangat panjang dipotong paksa
                    If sekarang <> "" Then hasil.Add(sekarang) : sekarang = ""
                    hasil.Add(k.Substring(0, lebar))
                    k = k.Substring(lebar)
                End While
                If sekarang = "" Then
                    sekarang = k
                ElseIf sekarang.Length + 1 + k.Length <= lebar Then
                    sekarang &= " " & k
                Else
                    hasil.Add(sekarang)
                    sekarang = k
                End If
            Next
            If sekarang <> "" OrElse hasil.Count = 0 Then hasil.Add(sekarang)
            Return hasil
        End Function

        Private Sub SusunBaris(data As NotaData)
            Dim culture = NotaData.IdCulture

            TambahTengah(NotaData.NamaToko, tebal:=True, besar:=True)
            TambahTengah(NotaData.KeteranganToko)
            Garis("="c)

            TambahLabel("No. Nota", data.NoNota)
            TambahLabel("Tanggal", CDate(data.Header("tgl_pesan")).ToString("dd/MM/yyyy", culture))
            TambahLabel("Kirim", data.TanggalKirim("dd/MM/yyyy"))
            TambahLabel("Pelanggan", data.Teks("nama"))
            If data.Teks("no_hp") <> "" Then TambahLabel("No. HP", data.Teks("no_hp"))
            Garis()

            ' Item: nama produk di satu baris, lalu "qty x harga        subtotal".
            Dim jumlahQty As Integer = 0
            For Each r As DataRow In data.Items.Rows
                Dim qty As Integer = Convert.ToInt32(r("qty"))
                jumlahQty += qty
                For Each potong In Bungkus(Convert.ToString(r("nama_produk")), _kolom)
                    Tambah(potong)
                Next
                Tambah("  " & qty.ToString("N0", culture) & " x " & NotaData.Angka(Convert.ToDecimal(r("harga_satuan"))),
                       NotaData.Angka(Convert.ToDecimal(r("subtotal"))))
            Next
            Garis()

            Tambah(data.Items.Rows.Count.ToString() & " item, " & jumlahQty.ToString("N0", culture) & " pcs")
            Tambah("TOTAL", NotaData.Angka(data.Nilai("total")), tebal:=True)
            Tambah("DIBAYAR", NotaData.Angka(data.SudahBayar))
            Tambah("SISA", NotaData.Angka(data.Nilai("sisa")), tebal:=True)
            Dim status As String = data.Teks("status_bayar")
            Tambah("STATUS", If(status = "LUNAS", "LUNAS", "BELUM LUNAS (" & status & ")"), tebal:=True)
            Garis("="c)

            Dim catatan As String = data.Teks("catatan")
            If catatan <> "" Then
                For Each potong In Bungkus("Catatan: " & catatan, _kolom)
                    Tambah(potong)
                Next
                Tambah("")
            End If

            TambahTengah(NotaData.PesanPenutup)
            TambahTengah(DateTime.Now.ToString("dd/MM/yyyy HH:mm", culture))
        End Sub

        ' ------------------------------------------------------------------
        ' Menggambar struk
        ' ------------------------------------------------------------------

        Private Sub Cetak(sender As Object, e As PrintPageEventArgs)
            Dim g As Graphics = e.Graphics
            Dim area As Rectangle = e.MarginBounds
            Dim y As Single = area.Top

            Using fBiasa As New Font("Consolas", _ukuranFont),
                  fTebal As New Font("Consolas", _ukuranFont, FontStyle.Bold),
                  fBesar As New Font("Consolas", _ukuranFont * 1.5F, FontStyle.Bold),
                  kanan As New StringFormat() With {.Alignment = StringAlignment.Far, .FormatFlags = StringFormatFlags.NoWrap},
                  tengah As New StringFormat() With {.Alignment = StringAlignment.Center, .FormatFlags = StringFormatFlags.NoWrap},
                  kiri As New StringFormat() With {.FormatFlags = StringFormatFlags.NoWrap}

                For Each b In _baris
                    Dim f As Font = If(b.Besar, fBesar, If(b.Tebal, fTebal, fBiasa))
                    Dim tinggi As Single = f.GetHeight(g)
                    Dim kotak As New RectangleF(area.Left, y, area.Width, tinggi)
                    If b.Tengah Then
                        g.DrawString(b.Kiri, f, Brushes.Black, kotak, tengah)
                    Else
                        g.DrawString(b.Kiri, f, Brushes.Black, kotak, kiri)
                        If b.Kanan <> "" Then g.DrawString(b.Kanan, f, Brushes.Black, kotak, kanan)
                    End If
                    y += tinggi
                Next
            End Using
            e.HasMorePages = False
        End Sub
    End Class
End Namespace
