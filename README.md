# macho-alfawe

App Android (.NET 10) que captura a tela e aplica um filtro visual em tempo real (nitidez, bloom, cor, vinheta e grão).

## Requisitos
- Android 13 ou superior (testado como alvo: MIUI 14)
- `dotnet workload install android`

## Uso
1. Compile e instale: `dotnet build -t:Run src/MachoAlfawe/MachoAlfawe.csproj`
2. Abra o app e toque em "Iniciar filtro".

## MIUI 14
Nas configurações do app, defina Economia de bateria como "Sem restrições", ative o início automático e fixe o app nos recentes, senão o sistema encerra o serviço.

## Limitação conhecida (Android 13)
A captura de "um único app" só existe a partir do Android 14. No 13, a captura inclui o próprio overlay, o que pode causar realimentação de imagem.
