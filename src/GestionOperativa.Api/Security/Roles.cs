namespace GestionOperativa.Api.Security;

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Operador = "Operador";
    public const string Auditor = "Auditor";

    public const string AdminYOperador = Administrador + "," + Operador;
}