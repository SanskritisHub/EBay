Adding SQL Server Persistence to the ASP.NET CORE SessionData
-----------------------------------------------------------------

This will install the SQL Cache tool to the Core runtime
1. dotnet tool install --global dotnet-sql-cache - 

2. Create a new schema if needed in the target database where you intend to store the SessionState table and index, if not then it will use dbo schema

This will create the table and index in the specified schema and the specified table name (i.e. sessiondata)
3. dotnet sql-cache create "Data Source=(local);Initial Catalog=VICDataServiceDB_V1;MultipleActiveResultSets=True;Connect Timeout=30;Integrated Security=SSPI;" "<schemaname>" "sessiondata"