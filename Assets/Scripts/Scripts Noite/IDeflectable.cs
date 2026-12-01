using UnityEngine;

public interface IDeflectable
{
    void Defletir(Vector3 novaDirecao, float multiplicadorVelocidade, float multiplicadorDano);
}