using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]

public class ResultadoNivelPendiente
{
    public string clientResultId;
    public long idNivel;
    public int puntaje;
    public int tiempo;
    public bool completado;
    public int jefesEliminados;
    public string creadoEn;
    public int monedasRecolectadas;
    public int enemigosEliminados;
    public int vidasRestantes;
    public bool esInvitado;
}

[Serializable]
public class ListaResultadosPendientes
{
    public List<ResultadoNivelPendiente> resultados = new List<ResultadoNivelPendiente>();
}

public static class ProgresoPendienteStore
{
    private const string Key = "progreso_nivel_pendiente";

    public static void Agregar(ResultadoNivelPendiente resultado)
    {
        if (resultado == null || string.IsNullOrWhiteSpace(resultado.clientResultId))
            return;

        ListaResultadosPendientes lista = CargarLista();

        bool yaExiste = lista.resultados.Exists(r => r.clientResultId == resultado.clientResultId);

        if (!yaExiste)
            lista.resultados.Add(resultado);

        GuardarLista(lista);
    }

    public static List<ResultadoNivelPendiente> ObtenerTodos()
    {
        return CargarLista().resultados;
    }

    public static List<ResultadoNivelPendiente> ObtenerSinInvitado()
    {
        return CargarLista().resultados.FindAll(r => !r.esInvitado);
    }

    public static List<ResultadoNivelPendiente> ObtenerInvitado()
    {
        return CargarLista().resultados.FindAll(r => r.esInvitado);
    }

    public static void Eliminar(string clientResultId)
    {
        if (string.IsNullOrWhiteSpace(clientResultId))
            return;

        ListaResultadosPendientes lista = CargarLista();

        lista.resultados.RemoveAll(r => r.clientResultId == clientResultId);

        GuardarLista(lista);
    }

    public static bool TienePendientes()
    {
        return CargarLista().resultados.Count > 0;
    }

    public static bool TieneProgresoInvitado()
    {
        return CargarLista().resultados.Exists(r => r.esInvitado);
    }

    public static void EliminarInvitado()
    {
        ListaResultadosPendientes lista = CargarLista();
        lista.resultados.RemoveAll(r => r.esInvitado);
        GuardarLista(lista);
    }

    public static string ObtenerResumenInvitado()
    {
        List<ResultadoNivelPendiente> resultados = ObtenerInvitado();

        if (resultados.Count == 0)
            return "No hay progreso de invitado guardado.";

        int puntos = 0;
        int tiempo = 0;
        int completados = 0;
        long nivelMasAlto = 0;
        string ultimaActualizacion = "";

        foreach (ResultadoNivelPendiente resultado in resultados)
        {
            puntos += resultado.puntaje;
            tiempo += resultado.tiempo;

            if (resultado.completado)
                completados++;

            if (resultado.idNivel > nivelMasAlto)
                nivelMasAlto = resultado.idNivel;

            if (string.CompareOrdinal(resultado.creadoEn, ultimaActualizacion) > 0)
                ultimaActualizacion = resultado.creadoEn;
        }

        return "Progreso local de invitado\n" +
            "Niveles completados: " + completados + "\n" +
            "Nivel mas avanzado: " + nivelMasAlto + "\n" +
            "Puntos: " + puntos + "\n" +
            "Tiempo: " + tiempo + "s\n" +
            "Ultima actualizacion: " + (string.IsNullOrWhiteSpace(ultimaActualizacion) ? "Sin fecha" : ultimaActualizacion);
    }

    public static void LimpiarTodo()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    private static ListaResultadosPendientes CargarLista()
    {
        string json = PlayerPrefs.GetString(Key, "");

        if (string.IsNullOrWhiteSpace(json))
            return new ListaResultadosPendientes();

        try
        {
            ListaResultadosPendientes lista = JsonUtility.FromJson<ListaResultadosPendientes>(json);
            return lista ?? new ListaResultadosPendientes();
        }
        catch
        {
            return new ListaResultadosPendientes();
        }
    }

    private static void GuardarLista(ListaResultadosPendientes lista)
    {
        string json = JsonUtility.ToJson(lista);
        PlayerPrefs.SetString(Key, json);
        PlayerPrefs.Save();
    }
}
