# Logo für den PDF-Druck

Das echte Logo (`LMU_Logo_RGB_FlaechigGruen.png`) darf nicht veröffentlicht werden und gehört deshalb **nicht** ins Repository.

- Liegt die Datei lokal in diesem Ordner, wird sie beim Build eingebettet und im PDF-Kopf verwendet.
- Fehlt sie (z. B. nach einem frischen Clone), bettet der Build automatisch `Logo.example.png` (Platzhalter) unter demselben Namen ein. Das Programm baut und druckt dann mit dem Platzhalter.

Zum Ersetzen einfach die echte PNG (Seitenverhältnis ca. 574 × 272) unter dem Namen `LMU_Logo_RGB_FlaechigGruen.png` hier ablegen. Die Dateinamen `LMU_Logo_*.png` stehen in der `.gitignore`.
