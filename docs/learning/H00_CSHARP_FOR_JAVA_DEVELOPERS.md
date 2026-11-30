# C# y .NET para desarrolladores Java en MJ-H00

## Herramientas y ejecución

| En H00 | Equivalencia aproximada en Java |
| --- | --- |
| **.NET SDK** incluye el compilador, la CLI `dotnet`, MSBuild, NuGet y plantillas. `global.json` selecciona el SDK para el checkout. | Un JDK más las herramientas de build y gestión de dependencias. |
| **CLR** ejecuta código intermedio administrado, proporciona recolección de basura y puede compilar código durante la ejecución. El Desktop Runtime agrega las bibliotecas de WinForms. | JVM y runtime de Java. |
| **Solution** (`MouJig.slnx`) agrupa proyectos para el IDE y la CLI. Un **Project** describe una unidad de compilación. | Un build multiproyecto de Gradle o un reactor Maven, aunque la solución solo agrupa y el proyecto define cómo se compila. |
| **`.csproj`** declara el framework, las referencias y las opciones del proyecto. El SDK incorpora los `.cs` automáticamente y `Directory.Build.props` comparte opciones. | `pom.xml` o `build.gradle` con configuración común del proyecto padre. |
| **MSBuild** evalúa propiedades, elementos y targets para resolver el grafo y ejecutar el build. | Maven o Gradle para el flujo de build. |
| **NuGet** resuelve paquetes y versiones para `PackageReference`. En H00 los paquetes explícitos son de pruebas. | Maven Central y las declaraciones de dependencias de Maven o Gradle. |
| **Assembly** agrupa código compilado y metadatos. Una biblioteca administrada suele ser un `.dll`. Este proyecto WinForms genera `MouJig.dll` y el app host Windows `MouJig.exe`. | Un JAR, con un launcher separado cuando la aplicación lo necesita. |

El `TargetFramework` selecciona las API objetivo del proyecto. `net10.0` sirve para Core, Application y las pruebas. `net10.0-windows` habilita el objetivo de Windows para la infraestructura y el shell. `UseWindowsForms` integra WinForms en el proyecto Desktop. Una referencia a otro proyecto se declararía con `ProjectReference` y permitiría al compilador resolver los tipos de ese assembly, parecido a la dependencia entre módulos en Maven. Cada proyecto productivo H00 se compila independientemente.

## Código que aparece en el shell

```csharp
namespace MouJig.Desktop;

public partial class MainForm : Form
{
    public MainForm()
    {
        InitializeComponent();
    }
}
```

Este fragmento omite la lectura de versión del constructor real. El `namespace` agrupa tipos y se parece a `package` en Java. `: Form` expresa herencia. `partial` permite que el compilador combine las partes que están en `MainForm.cs` y `MainForm.Designer.cs`, algo para lo que Java normalmente usaría otra clase o delegación. `Form.Text` es una **propiedad** que leés o asignás mediante sintaxis de campo. Su acceso puede ejecutar lógica, como con `getTitle()` y `setTitle()` en Java.

Con **nullable reference types**, `string` expresa que el código espera un valor y `string?` permite `null`. El compilador analiza el flujo y avisa en usos inseguros. Java suele apoyarse en anotaciones y analizadores externos para obtener un efecto similar. **Implicit usings** permite que el SDK genere importaciones comunes para el proyecto. Los `using` de namespaces son comparables a los `import` de Java.

`Program.Main` es la entrada del ejecutable, similar a `main` en Java. `[STAThread]` configura el modelo de hilos COM que necesita WinForms para interoperar con funciones de escritorio. `ApplicationConfiguration.Initialize()` aplica las opciones de WinForms generadas durante el build, y `Application.Run(new MainForm())` inicia el bucle de mensajes de Windows para la ventana principal.

## Pruebas y CLI

En **xUnit**, `[Fact]` identifica un caso sin parámetros, como `@Test` de JUnit. `[Theory]` con `[InlineData]` define variantes, como `@ParameterizedTest` con `@CsvSource` o un `@DataProvider` de TestNG. Las cuatro variantes de H00 comprueban los límites de cada proyecto productivo. Un caso adicional verifica la solución.

| Comando desde la raíz | Qué hace |
| --- | --- |
| `dotnet restore MouJig.slnx` | Resuelve dependencias y prepara los assets, parecido a la resolución que Maven o Gradle realiza antes de compilar. |
| `dotnet build MouJig.slnx -c Release --no-restore` | Compila con la configuración Release y usa los paquetes restaurados. |
| `dotnet test MouJig.slnx -c Release --no-build` | Descubre y ejecuta las pruebas sobre el build existente, como la fase `test` de Maven una vez compilado. |
| `dotnet run --project src/MouJig.Desktop/MouJig.Desktop.csproj -c Release --no-build` | Arranca la aplicación local compilada. |
| `dotnet publish src/MouJig.Desktop/MouJig.Desktop.csproj` | Prepara archivos para distribución, un paso de empaquetado donde se eligen el runtime y el formato. La distribución se evaluará en MJ-H04. |
