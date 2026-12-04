using System;

[Serializable]
public class TokenEnemigos
{
    public int cantidad;

    public void Añadir(int cantidad)
    {
        if (cantidad <= 0)
            return;

        this.cantidad += cantidad;
    }

    public bool Gastar(int cantidad)
    {
        if (cantidad <= 0 || this.cantidad < cantidad)
            return false;

        this.cantidad -= cantidad;
        return true;
    }
}
