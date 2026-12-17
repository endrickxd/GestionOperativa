namespace GestionOperativa.Domain.Enums;

public enum RolUsuario
{
    Administrador = 1,
    Operador = 2,
    Auditor = 3
}

public enum TipoMovimiento
{
    Entrada = 1,
    Salida = 2,
    Ajuste = 3
}

/// <summary>Un producto se vende; un insumo se consume internamente y no se factura.</summary>
public enum TipoItem
{
    Producto = 1,
    Insumo = 2
}
