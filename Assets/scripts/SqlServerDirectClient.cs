using UnityEngine;

#if NET_STANDARD_2_1
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
#endif
#elif NET_4_6
using System;
using System.Data;
using System.Data.SqlClient;
#endif

#if NET_STANDARD_2_1 && UNITY_EDITOR
[InitializeOnLoad]
internal static class SqlServerProfileSetup
{
    static SqlServerProfileSetup()
    {
        EditorApplication.delayCall += EnableSqlClientProfile;
    }

    private static void EnableSqlClientProfile()
    {
        var target = NamedBuildTarget.Standalone;
        if (PlayerSettings.GetApiCompatibilityLevel(target) != ApiCompatibilityLevel.NET_Unity_4_8)
        {
            PlayerSettings.SetApiCompatibilityLevel(target, ApiCompatibilityLevel.NET_Unity_4_8);
            Debug.LogWarning("SQL demo: Unity is switching Standalone to .NET Framework 4.8 and will recompile once.");
        }
    }
}
#endif

/// <summary>Simple one-file Unity to Microsoft SQL Server classroom example.</summary>
public sealed class SqlServerDirectClient : MonoBehaviour
{
#if NET_4_6
    [SerializeField] private string server = "mail.vk.edu.ee";
    [SerializeField] private string database = "db_Leonti";
    [SerializeField] private string userName = "lemish";

    private string password = "";
    private string textToSave = "Unity connection test";
    private string statusMessage = "Enter the SQL password and click Connect.";
    private bool connected;
    private int lastSavedId;
    private bool connectionWindowVisible = true;
    private CursorLockMode previousCursorLockState;
    private bool previousCursorVisible;
    private Behaviour playerController;
    private bool playerControllerWasEnabled;

    private void OnEnable()
    {
        previousCursorLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        playerController = FindFirstObjectByType<FirstPersonController>();
        playerControllerWasEnabled = playerController != null && playerController.enabled;
        DisablePlayerControl();
    }

    private void OnDisable()
    {
        RestoreCursor();
        if (playerController != null)
            playerController.enabled = playerControllerWasEnabled;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateDemoObject()
    {
        if (FindFirstObjectByType<SqlServerDirectClient>() != null)
            return;

        var gameObject = new GameObject("SQL Server Demo (automatic)");
        DontDestroyOnLoad(gameObject);
        gameObject.AddComponent<SqlServerDirectClient>();
    }

    private void OnGUI()
    {
        if (!connectionWindowVisible)
        {
            GUILayout.BeginArea(new Rect(12f, 12f, 300f, 90f), GUI.skin.window);
            GUILayout.Label("SQL Server connected");
            if (GUILayout.Button("Change connection", GUILayout.Height(30f)))
                OpenConnectionWindow();
            GUILayout.EndArea();
            return;
        }

        GUILayout.BeginArea(new Rect(12f, 12f, 380f, 340f), GUI.skin.window);
        GUILayout.Label("Unity to Microsoft SQL Server");
        GUILayout.Label("Server");
        server = GUILayout.TextField(server);
        GUILayout.Label("Database");
        database = GUILayout.TextField(database);
        GUILayout.Label("User name");
        userName = GUILayout.TextField(userName);
        GUILayout.Label("Password (kept in memory only)");
        password = GUILayout.PasswordField(password, '*');

        if (GUILayout.Button("Connect and prepare table", GUILayout.Height(30f)))
            TestConnection();

        GUI.enabled = connected;
        GUILayout.Label("Text to save");
        textToSave = GUILayout.TextArea(textToSave, GUILayout.Height(55f));
        if (GUILayout.Button("Save text to SQL Server", GUILayout.Height(30f)))
            SaveText();
        GUI.enabled = true;

        if (lastSavedId > 0)
            GUILayout.Label("Last saved row ID: " + lastSavedId);
        GUILayout.Label(statusMessage, GUI.skin.box);
        GUILayout.EndArea();
    }

    private void OpenConnectionWindow()
    {
        previousCursorLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        connectionWindowVisible = true;
        DisablePlayerControl();
    }

    private void CloseConnectionWindow()
    {
        connectionWindowVisible = false;
        RestoreCursor();
        if (playerController != null)
            playerController.enabled = playerControllerWasEnabled;
    }

    private void DisablePlayerControl()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (playerController != null)
            playerController.enabled = false;
    }

    private void RestoreCursor()
    {
        Cursor.lockState = previousCursorLockState;
        Cursor.visible = previousCursorVisible;
    }

    private string BuildConnectionString()
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = server,
            InitialCatalog = database,
            UserID = userName,
            Password = password,
            Encrypt = true,
            TrustServerCertificate = true,
            ConnectTimeout = 8,
            ApplicationName = "Unity SQL classroom demo"
        };
        return builder.ConnectionString;
    }

    private string BuildConnectionString(string databaseName)
    {
        var builder = new SqlConnectionStringBuilder(BuildConnectionString())
        {
            InitialCatalog = databaseName
        };
        return builder.ConnectionString;
    }

    private void TestConnection()
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            connected = false;
            statusMessage = "Enter the SQL password first.";
            return;
        }

        try
        {
            EnsureDatabaseExists();
            using (var connection = new SqlConnection(BuildConnectionString(database)))
            {
                connection.Open();
                CreateTableIfMissing(connection);
            }
            connected = true;
            statusMessage = "Connected. Table dbo.UnityData is ready.";
            Debug.Log(statusMessage, this);
            CloseConnectionWindow();
        }
        catch (Exception exception)
        {
            connected = false;
            statusMessage = "Connection failed: " + exception.Message;
            Debug.LogError(statusMessage, this);
        }
    }

    private void EnsureDatabaseExists()
    {
        var databaseName = database.Trim();
        if (string.IsNullOrWhiteSpace(databaseName) ||
            databaseName.Length > 128 ||
            databaseName.IndexOfAny(new[] { '[', ']', ';', '\r', '\n' }) >= 0)
        {
            throw new ArgumentException("Database name contains unsupported characters.");
        }

        const string sql = @"
IF DB_ID(@databaseName) IS NULL
BEGIN
    DECLARE @sql NVARCHAR(MAX) =
        N'CREATE DATABASE ' + QUOTENAME(@databaseName);
    EXEC (@sql);
END;";
        using (var connection = new SqlConnection(BuildConnectionString("master")))
        using (var command = new SqlCommand(sql, connection))
        {
            command.Parameters.Add("@databaseName", SqlDbType.NVarChar, 128).Value = databaseName;
            connection.Open();
            command.ExecuteNonQuery();
        }
    }

    private static void CreateTableIfMissing(SqlConnection connection)
    {
        const string sql = @"
IF OBJECT_ID(N'dbo.UnityData', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UnityData
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UnityData PRIMARY KEY,
        Message NVARCHAR(500) NOT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_UnityData_CreatedAtUtc DEFAULT SYSUTCDATETIME()
    );
END;";
        using (var command = new SqlCommand(sql, connection))
            command.ExecuteNonQuery();
    }

    private void SaveText()
    {
        if (!connected)
        {
            statusMessage = "Connect first.";
            return;
        }
        if (string.IsNullOrWhiteSpace(textToSave))
        {
            statusMessage = "Enter some text to save.";
            return;
        }

        const string sql = @"
INSERT INTO dbo.UnityData (Message) VALUES (@message);
SELECT CAST(SCOPE_IDENTITY() AS INT);";
        try
        {
            using (var connection = new SqlConnection(BuildConnectionString()))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@message", SqlDbType.NVarChar, 500).Value = textToSave.Trim();
                connection.Open();
                lastSavedId = Convert.ToInt32(command.ExecuteScalar());
            }
            statusMessage = "Saved successfully. Row ID: " + lastSavedId;
            Debug.Log(statusMessage, this);
        }
        catch (Exception exception)
        {
            statusMessage = "Save failed: " + exception.Message;
            Debug.LogError(statusMessage, this);
        }
    }
#elif NET_STANDARD_2_1
    private void Awake()
    {
        Debug.LogWarning("Unity is enabling the .NET Framework profile for the SQL demo. Wait for script recompilation.", this);
    }
#else
    private void Awake()
    {
        Debug.LogError("This SQL demo needs Unity's .NET Framework 4.8 profile and a Standalone project.", this);
    }
#endif
}


