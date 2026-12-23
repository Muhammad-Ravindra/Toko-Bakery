Imports System
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Windows.Forms
Imports Microsoft.Win32

Namespace TokoRotiVB
    ''' <summary>
    ''' Export DataGridView ke CSV yang langsung rapi saat dibuka di Excel:
    ''' - pemisah kolom mengikuti pengaturan Region Windows (Indonesia memakai ";"),
    '''   sehingga setiap data masuk ke kolomnya sendiri;
    ''' - angka ditulis sebagai angka murni (bisa dijumlah di Excel);
    ''' - tanggal ditulis yyyy-MM-dd sehingga dikenali Excel sebagai tanggal.
    ''' </summary>
    Friend NotInheritable Class CsvExporter
        Private Sub New()
        End Sub

        Public Shared Sub ExportGrid(grid As DataGridView, filePath As String)
            Dim pemisah As String = AmbilPemisahKolom()
            Dim desimal As String = AmbilPemisahDesimal()
            Dim kolom = grid.Columns.Cast(Of DataGridViewColumn)().
                Where(Function(c) c.Visible).
                OrderBy(Function(c) c.DisplayIndex).ToList()

            Dim sb As New StringBuilder()
            sb.AppendLine(String.Join(pemisah, kolom.Select(Function(c) Escape(c.HeaderText, pemisah))))

            For Each row As DataGridViewRow In grid.Rows
                If row.IsNewRow Then Continue For
                Dim sel = kolom.Select(Function(c) Escape(FormatNilai(row.Cells(c.Index).Value, desimal), pemisah))
                sb.AppendLine(String.Join(pemisah, sel))
            Next

            ' UTF-8 dengan BOM supaya huruf non-ASCII terbaca benar di Excel.
            File.WriteAllText(filePath, sb.ToString(), New UTF8Encoding(True))
        End Sub

        Private Shared Function FormatNilai(nilai As Object, desimal As String) As String
            If nilai Is Nothing OrElse nilai Is DBNull.Value Then Return String.Empty

            If TypeOf nilai Is DateTime Then
                Dim tgl As DateTime = CType(nilai, DateTime)
                Return If(tgl.TimeOfDay = TimeSpan.Zero,
                          tgl.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                          tgl.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
            End If

            If TypeOf nilai Is TimeSpan Then
                Return CType(nilai, TimeSpan).ToString("hh\:mm", CultureInfo.InvariantCulture)
            End If

            If TypeOf nilai Is Decimal OrElse TypeOf nilai Is Double OrElse TypeOf nilai Is Single OrElse
               TypeOf nilai Is Integer OrElse TypeOf nilai Is Long OrElse TypeOf nilai Is Short OrElse
               TypeOf nilai Is UInteger OrElse TypeOf nilai Is ULong OrElse TypeOf nilai Is Byte Then
                Dim angka As String = Convert.ToDecimal(nilai).ToString("0.##", CultureInfo.InvariantCulture)
                Return angka.Replace(".", desimal)
            End If

            Return Convert.ToString(nilai, CultureInfo.CurrentCulture)
        End Function

        Private Shared Function Escape(teks As String, pemisah As String) As String
            If teks Is Nothing Then Return String.Empty
            If teks.Contains(pemisah) OrElse teks.Contains(""""c) OrElse teks.Contains(vbCr) OrElse teks.Contains(vbLf) Then
                Return """" & teks.Replace("""", """""") & """"
            End If
            Return teks
        End Function

        ' Excel membaca CSV memakai "List separator" dari Region Windows.
        Private Shared Function AmbilPemisahKolom() As String
            Dim nilai As String = BacaRegional("sList")
            If String.IsNullOrEmpty(nilai) Then nilai = CultureInfo.CurrentCulture.TextInfo.ListSeparator
            Return If(String.IsNullOrEmpty(nilai), ";", nilai)
        End Function

        Private Shared Function AmbilPemisahDesimal() As String
            Dim nilai As String = BacaRegional("sDecimal")
            If String.IsNullOrEmpty(nilai) Then nilai = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator
            Return If(String.IsNullOrEmpty(nilai), ",", nilai)
        End Function

        Private Shared Function BacaRegional(nama As String) As String
            Try
                Using key As RegistryKey = Registry.CurrentUser.OpenSubKey("Control Panel\International")
                    If key Is Nothing Then Return Nothing
                    Return TryCast(key.GetValue(nama), String)
                End Using
            Catch
                Return Nothing
            End Try
        End Function
    End Class
End Namespace
