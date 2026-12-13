Imports System
Imports System.Data
Imports System.Drawing
Imports System.Drawing.Printing
Imports System.Windows.Forms

Namespace TokoRotiVB
    ' Nota besar (kertas A4 / Letter).
    ' Pakai: NotaPrinter.TampilkanPreview(Me, idPesanan)
    Friend NotInheritable Class NotaPrinter
        Private ReadOnly _data As NotaData
        Private _barisBerikutnya As Integer = 0   ' item pertama yang dicetak di halaman berikutnya
        Private _halaman As Integer = 0

        Private Sub New(data As NotaData)
            _data = data
        End Sub

        Public Shared Sub TampilkanPreview(owner As IWin32Window, idPesanan As Integer)
            Dim dokumen As PrintDocument = BuatDokumen(idPesanan)
            If dokumen Is Nothing Then
                MessageBox.Show(owner, "Nota #" & idPesanan.ToString() & " tidak ditemukan.", "Cetak Nota", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            NotaData.TampilkanPreview(owner, dokumen, "Pratinjau Nota #" & idPesanan.ToString("D5"), New Size(900, 1000))
        End Sub

        ' Menyiapkan PrintDocument untuk satu pesanan. Nothing jika pesanan tidak ada.
        Public Shared Function BuatDokumen(idPesanan As Integer) As PrintDocument
            Dim data As NotaData = NotaData.Muat(idPesanan)
            If data Is Nothing Then Return Nothing

            Dim nota As New NotaPrinter(data)
            Dim dokumen As New PrintDocument()
            dokumen.DocumentName = "Nota " & data.NoNota
            AddHandler dokumen.BeginPrint, Sub(s, e)
                                               nota._barisBerikutnya = 0
                                               nota._halaman = 0
                                           End Sub
            AddHandler dokumen.PrintPage, AddressOf nota.CetakHalaman
            Return dokumen
        End Function

        Private Sub CetakHalaman(sender As Object, e As PrintPageEventArgs)
            _halaman += 1
            Dim g As Graphics = e.Graphics
            Dim area As Rectangle = e.MarginBounds
            Dim x As Single = area.Left
            Dim lebar As Single = area.Width
            Dim y As Single = area.Top
            Dim items As DataTable = _data.Items
            Dim culture = NotaData.IdCulture

            Using fJudul As New Font("Segoe UI", 18, FontStyle.Bold),
                  fSub As New Font("Segoe UI", 9),
                  fNota As New Font("Segoe UI", 13, FontStyle.Bold),
                  fLabel As New Font("Segoe UI", 9),
                  fIsi As New Font("Segoe UI", 9, FontStyle.Bold),
                  fTabelHead As New Font("Segoe UI", 9, FontStyle.Bold),
                  fTabel As New Font("Segoe UI", 9),
                  fTotal As New Font("Segoe UI", 11, FontStyle.Bold),
                  fKecil As New Font("Segoe UI", 8, FontStyle.Italic),
                  garisTebal As New Pen(Color.Black, 1.5F),
                  garisTipis As New Pen(Color.Gray, 0.5F),
                  kiri As New StringFormat() With {.Alignment = StringAlignment.Near, .Trimming = StringTrimming.EllipsisCharacter, .FormatFlags = StringFormatFlags.NoWrap},
                  kanan As New StringFormat() With {.Alignment = StringAlignment.Far, .FormatFlags = StringFormatFlags.NoWrap},
                  tengah As New StringFormat() With {.Alignment = StringAlignment.Center}

                ' ---------- Kepala nota ----------
                g.DrawString(NotaData.NamaToko, fJudul, Brushes.Black, New RectangleF(x, y, lebar, 34), tengah)
                y += 34
                g.DrawString(NotaData.KeteranganToko, fSub, Brushes.DimGray, New RectangleF(x, y, lebar, 18), tengah)
                y += 24
                g.DrawLine(garisTebal, x, y, x + lebar, y)
                y += 8

                g.DrawString("NOTA PESANAN", fNota, Brushes.Black, x, y)
                g.DrawString("No. " & _data.NoNota, fNota, Brushes.Black, New RectangleF(x, y, lebar, 26), kanan)
                y += 32

                ' ---------- Data pesanan (kiri) & pelanggan (kanan) ----------
                Dim kolomKanan As Single = x + lebar / 2 + 10
                Dim lebarLabel As Single = 105
                Dim lebarKolom As Single = lebar / 2 - 10
                Dim yKiri As Single = y, yKanan As Single = y

                ' Menggambar "label  isi" lalu mengembalikan posisi Y baris berikutnya.
                Dim baris = Function(kolomX As Single, posY As Single, label As String, isi As String) As Single
                                g.DrawString(label, fLabel, Brushes.DimGray, kolomX, posY)
                                g.DrawString(isi, fIsi, Brushes.Black, New RectangleF(kolomX + lebarLabel, posY, lebarKolom - lebarLabel, 34))
                                Dim tinggi As Single = g.MeasureString(isi, fIsi, CInt(lebarKolom - lebarLabel)).Height
                                Return posY + Math.Max(19, Math.Min(tinggi, 34) + 3)
                            End Function

                Dim kirim As String = _data.TanggalKirim("dd MMMM yyyy")
                If kirim.Length > 5 AndAlso kirim(kirim.Length - 3) = ":"c Then kirim = kirim.Insert(kirim.Length - 6, ",") & " WIB"

                yKiri = baris(x, yKiri, "Tanggal Pesan", CDate(_data.Header("tgl_pesan")).ToString("dd MMMM yyyy", culture))
                yKiri = baris(x, yKiri, "Tanggal Kirim", kirim)
                yKiri = baris(x, yKiri, "Sumber", _data.Teks("sumber"))
                yKiri = baris(x, yKiri, "Status", _data.Teks("status_pesanan"))

                yKanan = baris(kolomKanan, yKanan, "Pelanggan", _data.Teks("nama"))
                yKanan = baris(kolomKanan, yKanan, "No. HP", If(_data.Teks("no_hp") = "", "-", _data.Teks("no_hp")))
                yKanan = baris(kolomKanan, yKanan, "Alamat Kirim", If(_data.Teks("alamat") = "", "-", _data.Teks("alamat")))

                y = Math.Max(yKiri, yKanan) + 8

                ' ---------- Tabel item ----------
                ' Lebar kolom: No | Produk | Qty | Harga | Subtotal
                Dim wNo As Single = 35, wQty As Single = 50, wHarga As Single = 115, wSub As Single = 125
                Dim wProduk As Single = lebar - wNo - wQty - wHarga - wSub
                Dim xNo As Single = x, xProduk As Single = xNo + wNo, xQty As Single = xProduk + wProduk
                Dim xHarga As Single = xQty + wQty, xSub As Single = xHarga + wHarga
                Const TinggiBaris As Single = 22

                g.FillRectangle(Brushes.Gainsboro, x, y, lebar, TinggiBaris)
                g.DrawString("No", fTabelHead, Brushes.Black, New RectangleF(xNo + 4, y + 3, wNo, TinggiBaris), kiri)
                g.DrawString("Produk", fTabelHead, Brushes.Black, New RectangleF(xProduk, y + 3, wProduk, TinggiBaris), kiri)
                g.DrawString("Qty", fTabelHead, Brushes.Black, New RectangleF(xQty, y + 3, wQty - 6, TinggiBaris), kanan)
                g.DrawString("Harga", fTabelHead, Brushes.Black, New RectangleF(xHarga, y + 3, wHarga - 6, TinggiBaris), kanan)
                g.DrawString("Subtotal", fTabelHead, Brushes.Black, New RectangleF(xSub, y + 3, wSub - 4, TinggiBaris), kanan)
                y += TinggiBaris

                ' Ruang yang disisakan di bawah untuk ringkasan pembayaran + penutup.
                Const TinggiRingkasan As Single = 190

                While _barisBerikutnya < items.Rows.Count
                    Dim sisaRuang As Single = area.Bottom - y
                    Dim itemTerakhir As Boolean = (_barisBerikutnya = items.Rows.Count - 1)
                    Dim butuh As Single = TinggiBaris + If(itemTerakhir, TinggiRingkasan, 0)
                    If sisaRuang < butuh AndAlso _barisBerikutnya > 0 Then
                        ' Lanjut ke halaman berikutnya.
                        g.DrawString("Bersambung ke halaman berikutnya...", fKecil, Brushes.DimGray, x, y + 6)
                        e.HasMorePages = True
                        Return
                    End If

                    Dim r As DataRow = items.Rows(_barisBerikutnya)
                    g.DrawString((_barisBerikutnya + 1).ToString(), fTabel, Brushes.Black, New RectangleF(xNo + 4, y + 3, wNo, TinggiBaris), kiri)
                    g.DrawString(Convert.ToString(r("nama_produk")), fTabel, Brushes.Black, New RectangleF(xProduk, y + 3, wProduk - 6, TinggiBaris), kiri)
                    g.DrawString(Convert.ToInt32(r("qty")).ToString("N0", culture), fTabel, Brushes.Black, New RectangleF(xQty, y + 3, wQty - 6, TinggiBaris), kanan)
                    g.DrawString(NotaData.Rupiah(Convert.ToDecimal(r("harga_satuan"))), fTabel, Brushes.Black, New RectangleF(xHarga, y + 3, wHarga - 6, TinggiBaris), kanan)
                    g.DrawString(NotaData.Rupiah(Convert.ToDecimal(r("subtotal"))), fTabel, Brushes.Black, New RectangleF(xSub, y + 3, wSub - 4, TinggiBaris), kanan)
                    y += TinggiBaris
                    g.DrawLine(garisTipis, x, y, x + lebar, y)
                    _barisBerikutnya += 1
                End While

                ' ---------- Ringkasan pembayaran ----------
                y += 10
                Dim xLabelTotal As Single = x + lebar - 300

                Dim barisTotal = Sub(label As String, nilai As String, f As Font)
                                     g.DrawString(label, f, Brushes.Black, xLabelTotal, y)
                                     g.DrawString(nilai, f, Brushes.Black, New RectangleF(xLabelTotal, y, 300 - 4, 24), kanan)
                                     y += f.GetHeight(g) + 6
                                 End Sub

                barisTotal("Total", NotaData.Rupiah(_data.Nilai("total")), fTotal)
                barisTotal("Sudah Dibayar", NotaData.Rupiah(_data.SudahBayar), fTabel)
                g.DrawLine(garisTipis, xLabelTotal, y, x + lebar, y)
                y += 4
                barisTotal("Sisa Tagihan", NotaData.Rupiah(_data.Nilai("sisa")), fTotal)

                Dim statusBayar As String = _data.Teks("status_bayar")
                Dim teksStatus As String = If(statusBayar = "LUNAS", "LUNAS", "BELUM LUNAS (" & statusBayar & ")")
                Using fStatus As New Font("Segoe UI", 10, FontStyle.Bold)
                    g.DrawString("Status Pembayaran: " & teksStatus, fStatus,
                                 If(statusBayar = "LUNAS", Brushes.DarkGreen, Brushes.DarkRed), xLabelTotal, y + 2)
                End Using
                y += 30

                ' ---------- Catatan & penutup ----------
                Dim catatan As String = _data.Teks("catatan")
                If catatan <> "" Then
                    g.DrawString("Catatan: " & catatan, fTabel, Brushes.Black, New RectangleF(x, y, lebar, 40))
                    y += 40
                End If

                y += 10
                g.DrawLine(garisTebal, x, y, x + lebar, y)
                y += 8
                g.DrawString(NotaData.PesanPenutup, fSub, Brushes.Black, New RectangleF(x, y, lebar, 18), tengah)
                y += 18
                g.DrawString("Dicetak " & DateTime.Now.ToString("dd/MM/yyyy HH:mm", culture) & "  |  Halaman " & _halaman.ToString(),
                             fKecil, Brushes.DimGray, New RectangleF(x, y, lebar, 16), tengah)
            End Using

            e.HasMorePages = False
        End Sub
    End Class
End Namespace
