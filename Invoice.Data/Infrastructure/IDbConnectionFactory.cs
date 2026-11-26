using Microsoft.Data.SqlClient;

namespace Invoice.Data.Infrastructure
{
    public interface IDbConnectionFactory
    {
        SqlConnection CreateConnection();
    }
}
