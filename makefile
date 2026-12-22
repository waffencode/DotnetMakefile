build:
    dotnet build Example/Example.csproj
check: build
    dotnet build Example/Example.csproj --no-restore
test: build check
    dotnet test Example/Example.csproj
