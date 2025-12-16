// Tekla model information provider.
// Tekla modell információ lekérdezéséért felelős osztály.

using System;                               // Basic .NET types and exceptions. / Alap .NET típusok és kivételek.
// using Tekla.Structures.Model;            // Uncomment when Tekla Open API is available. / Vedd ki a kommentet, ha a Tekla Open API elérhető.

namespace SpeckleTeklaSync.Tekla
{
    /// <summary>
    /// Provides access to Tekla model metadata such as model name and path.
    /// Hozzáférést biztosít a Tekla modell metaadataihoz, például a névhez és az elérési úthoz.
    /// </summary>
    public sealed class TeklaModelInfoProvider
    {
        /// <summary>
        /// Gets the current model name from Tekla Structures.
        /// Lekéri az aktuális modell nevét a Tekla Structures-ből.
        /// </summary>
        /// <returns>
        /// string – The Tekla model name.
        /// string – A Tekla modell neve.
        /// </returns>
        public string GetModelName()
        {
            // TODO: Replace the placeholder implementation with actual Tekla Open API code.
            // TODO: Cseréld le ezt a helykitöltő implementációt a valódi Tekla Open API kódra.

            // Example Tekla implementation (uncomment when Tekla references are added):
            //
            // var model = new Model();                      // Create model handle. / Modell példány létrehozása.
            // ModelInfo info = model.GetInfo();            // Read model info. / Modell információ lekérése.
            // return info.ModelName;                       // Return the model name. / Modell név visszaadása.

            // For now throw a descriptive exception so that it fails fast during integration.
            // Egyelőre dobjunk leíró kivételt, hogy integrációnál azonnal lássuk a hiányt.
            throw new InvalidOperationException(
                "Tekla Open API is not referenced yet. Implement Tekla model access in TeklaModelInfoProvider.GetModelName()."
            );
        }

        /// <summary>
        /// Gets the current model directory path from Tekla Structures.
        /// Lekéri az aktuális modell könyvtárának elérési útját a Tekla Structures-ből.
        /// </summary>
        /// <returns>
        /// string – The directory path of the Tekla model.
        /// string – A Tekla modell könyvtárának elérési útja.
        /// </returns>
        public string GetModelPath()
        {
            // TODO: Replace the placeholder implementation with actual Tekla Open API code.
            // TODO: Cseréld le ezt a helykitöltő implementációt a valódi Tekla Open API kódra.

            // Example Tekla implementation (uncomment when Tekla references are added):
            //
            // var model = new Model();                      // Create model handle. / Modell példány létrehozása.
            // ModelInfo info = model.GetInfo();            // Read model info. / Modell információ lekérése.
            // return info.ModelPath;                       // Return the path. / Modell elérési út visszaadása.

            throw new InvalidOperationException(
                "Tekla Open API is not referenced yet. Implement Tekla model access in TeklaModelInfoProvider.GetModelPath()."
            );
        }
    }
}
