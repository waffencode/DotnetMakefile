build:
    dotnet build Example/Example.csproj
test: build
    dotnet test Example/Example.csproj