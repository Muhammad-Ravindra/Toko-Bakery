Imports System
Imports System.Configuration
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient

Namespace TokoRotiVB
    Partial Public Class FrmLogin
        Private Const DefaultConnStr As String = "Server=localhost;Database=toko_roti_roti;Uid=root;Pwd=;CharacterSet=utf8mb4;"

        Public Sub New()
            InitializeComponent()
            AddHandler btnLogin.Click, AddressOf btnLogin_Click
            AddHandler Me.Shown, Sub(sender, e) txtUsername.Focus()
        End Sub

        Private Sub btnLogin_Click(sender As Object, e As EventArgs)
            Login()
        End Sub

        Private Shared Function BuildConnectionString(userId As String, password As String) As String
            Dim baseSetting = ConfigurationManager.ConnectionStrings("TokoRotiDB")
            Dim baseConnStr As String = If(baseSetting IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(baseSetting.ConnectionString),
                                           baseSetting.ConnectionString, DefaultConnStr)
            Dim builder As New MySqlConnectionStringBuilder(baseConnStr) With {
                .UserID = userId,
                .Password = password,
                .ConnectionTimeout = 6,
                .CharacterSet = "utf8mb4"
            }
            Return builder.ConnectionString
        End Function

        Private Shared Function TryTestConnection(connStr As String, ByRef authFailed As Boolean) As Boolean
            authFailed = False
            Try
                Using connection As New MySqlConnection(connStr)
                    connection.Open()
                    Using command As New MySqlCommand("SELECT 1", connection)
                        command.ExecuteScalar()
                    End Using
                End Using
                Return True
            Catch ex As MySqlException When ex.Number = 1045 OrElse ex.Number = 1044
                authFailed = True
                Return False
            End Try
        End Function

        ' Hanya dua user MySQL ini yang boleh masuk ke aplikasi.
        ' Hak aksesnya diatur di database (lihat database\hak_akses_user.sql).
        Private Shared Function TentukanRole(username As String) As String
            Select Case username
                Case "owner" : Return "Owner"
                Case "kasir" : Return "Kasir"
                Case Else : Return String.Empty
            End Select
        End Function

        Private Shared Sub MuatInfoKaryawan(connStr As String, username As String, ByRef karyawanId As Integer?, ByRef roleDb As String)
            karyawanId = Nothing
            roleDb = String.Empty
            Try
                Using connection As New MySqlConnection(connStr)
                    connection.Open()
                    Using cmd As New MySqlCommand("SELECT id_karyawan, role FROM karyawan WHERE LOWER(nama) = LOWER(@nama) LIMIT 1", connection)
                        cmd.Parameters.AddWithValue("@nama", username)
                        Using reader = cmd.ExecuteReader()
                            If reader.Read() Then
                                karyawanId = reader.GetInt32(reader.GetOrdinal("id_karyawan"))
                                roleDb = reader.GetString(reader.GetOrdinal("role"))
                            End If
                        End Using
                    End Using
                End Using
            Catch
                ' Abaikan jika tabel karyawan belum memiliki data yang cocok.
            End Try
        End Sub

        Private Sub TampilkanLoginGagal()
            MessageBox.Show("Username atau password salah." & Environment.NewLine & Environment.NewLine &
                            "Akun yang tersedia:" & Environment.NewLine &
                            "- Owner: owner" & Environment.NewLine &
                            "- Kasir: kasir",
                            "Login Gagal", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtPassword.Clear()
            txtPassword.Focus()
        End Sub

        Private Sub Login()
            ' Username MySQL peka huruf besar/kecil, jadi disamakan ke huruf kecil.
            Dim username As String = txtUsername.Text.Trim().ToLowerInvariant()
            Dim password As String = txtPassword.Text
            Dim inginOwner As Boolean = chkLoginOwner.Checked

            If String.IsNullOrWhiteSpace(username) Then
                MessageBox.Show("Username wajib diisi.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtUsername.Focus()
                Return
            End If

            If String.IsNullOrEmpty(password) Then
                MessageBox.Show("Password wajib diisi.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtPassword.Focus()
                Return
            End If

            ' Hanya user owner dan kasir yang boleh masuk (bukan root / user MySQL lain).
            Dim role As String = TentukanRole(username)
            If String.IsNullOrEmpty(role) Then
                TampilkanLoginGagal()
                Return
            End If

            Try
                ' Login langsung sebagai user MySQL. Tidak ada fallback ke root,
                ' sehingga hak akses database (GRANT) selalu berlaku.
                Dim activeConnStr As String = BuildConnectionString(username, password)
                Dim authFailed As Boolean = False
                If Not TryTestConnection(activeConnStr, authFailed) Then
                    TampilkanLoginGagal()
                    Return
                End If

                ' Cocokkan data opsional di tabel karyawan (jika sudah diisi).
                Dim karyawanId As Integer? = Nothing
                Dim roleDb As String = String.Empty
                MuatInfoKaryawan(activeConnStr, username, karyawanId, roleDb)

                ' Validasi checkbox "Login as owner".
                If inginOwner AndAlso Not String.Equals(role, "Owner", StringComparison.OrdinalIgnoreCase) Then
                    MessageBox.Show("Akun '" & username & "' tidak memiliki hak akses Owner.",
                                    "Akses Ditolak", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    txtPassword.Clear()
                    txtPassword.Focus()
                    Return
                End If

                AppSession.ConnectionString = activeConnStr
                AppSession.Username = username
                AppSession.KaryawanId = karyawanId
                AppSession.Role = role

                txtPassword.Clear()
                Dim dashboard As New FrmDashboard()
                AddHandler dashboard.FormClosed, Sub(sender2, e2)
                                                     If Not IsDisposed Then
                                                         AppSession.Clear()
                                                         Show()
                                                         txtPassword.Clear()
                                                         txtUsername.Focus()
                                                     End If
                                                 End Sub
                Hide()
                dashboard.Show()
            Catch ex As MySqlException
                MessageBox.Show("Tidak dapat terhubung ke MySQL. Periksa server, nama database, dan hak akses." &
                                Environment.NewLine & Environment.NewLine & ex.Message,
                                "Login Gagal", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Catch ex As Exception
                UiHelpers.ShowError(ex, "Login gagal")
            End Try
        End Sub
    End Class
End Namespace
