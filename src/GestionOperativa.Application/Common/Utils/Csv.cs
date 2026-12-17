using System.Globalization;
using System.Text;

namespace GestionOperativa.Application.Common.Utils;

public static class Csv
{
    /// <summary>Genera un CSV en UTF-8 con BOM, para que Excel respete las tildes.</summary>
    public static byte[] Generar(IEnumerable<string> encabezados, IEnumerable<IEnumerable<object?>> filas)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", encabezados.Select(Escapar)));

        foreach (var fila in filas)
            sb.AppendLine(string.Join(",", fila.Select(v => Escapar(Formatear(v)))));

        var bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble();
        return bom.Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string Formatear(object? valor) => valor switch
    {
        null => "",
        DateTime d => d.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        decimal m => m.ToString("0.00", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => valor.ToString() ?? ""
    };

    private static string Escapar(string texto)
    {
        // Evita la inyección de fórmulas al abrir el archivo en Excel
        if (texto.Length > 0 && EsPeligroso(texto))
            texto = "'" + texto;

        if (texto.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
            texto = "\"" + texto.Replace("\"", "\"\"") + "\"";

        return texto;
    }

    private static bool EsPeligroso(string texto)
    {
        var primero = texto[0];
        if (primero is '=' or '+' or '@') return true;
        if (primero == '-')
            return !decimal.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out _);
        return false;
    }
}
