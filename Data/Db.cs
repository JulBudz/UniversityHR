using Microsoft.Data.SqlClient;
using System.Data;

namespace UniversityHR.Data;

public static class Db
{
    // Windows Authentication. If your SQL Server instance changes, edit Server here.
    private const string Server = @"localhost\SQLEXPRESS";
    private const string Database = "UniversityHR";

    private static string ConnectionString =>
        $"Server={Server};Database={Database};Integrated Security=True;TrustServerCertificate=True;Encrypt=True;";

    public static SqlConnection OpenConnection()
    {
        var connection = new SqlConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    public static DataTable Query(string sql, params SqlParameter[] parameters)
    {
        using var connection = OpenConnection();
        using var command = new SqlCommand(sql, connection);
        if (parameters.Length > 0) command.Parameters.AddRange(parameters);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static DataTable Procedure(string procedureName, params SqlParameter[] parameters)
    {
        using var connection = OpenConnection();
        using var command = new SqlCommand(procedureName, connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 60
        };
        if (parameters.Length > 0) command.Parameters.AddRange(parameters);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static int Execute(string sql, params SqlParameter[] parameters)
    {
        using var connection = OpenConnection();
        using var command = new SqlCommand(sql, connection);
        if (parameters.Length > 0) command.Parameters.AddRange(parameters);
        return command.ExecuteNonQuery();
    }
}
