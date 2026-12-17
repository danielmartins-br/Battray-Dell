# Battray Dell

**Português** · [English](README.en.md)

Mostra a porcentagem de bateria do teclado e do mouse Dell KM5221W em dois ícones na bandeja do Windows. A leitura é feita pelo receptor USB de 2,4 GHz, sem precisar do aplicativo da Dell.

## Compatibilidade testada

- Windows 11 x64.
- Teclado Dell KB3121W e mouse Dell MS3121W.
- Receptor Dell `413C:2514`, revisão USB `0228`.
- <img width="436" height="140" alt="image" src="https://github.com/user-attachments/assets/71c003d3-f0cf-4775-9a8b-a3dc5ffa008b" />
- <img width="401" height="132" alt="image" src="https://github.com/user-attachments/assets/0c09d402-4c1a-4890-917b-4d93cb4f95e8" />



Outros modelos, receptores e arquiteturas ainda precisam de validação.

## Como usar

1. Extraia o executável portátil, se estiver em um ZIP, e coloque `BattrayDell.exe` em uma pasta que pretende manter. O executável inclui o runtime do .NET.
2. Abra `BattrayDell.exe`. Se o Windows colocar os ícones no menu `^`, arraste-os para a bandeja ao lado do relógio.
3. Passe o ponteiro sobre cada número para identificar o dispositivo. Clique em qualquer ícone para atualizar na hora. A atualização automática ocorre a cada dois minutos.

Se um ícone mostrar `--`, verifique se o receptor está conectado e se o periférico está ligado. Mova o mouse ou pressione uma tecla para despertar o dispositivo e clique no ícone para consultar novamente.

## Desativar e reativar o medidor

- **Fechar o medidor agora.** Clique com o botão direito em qualquer um dos ícones e escolha **Sair**.
- **Voltar a exibir os percentuais.** Abra novamente `BattrayDell.exe`.
- **Controlar a abertura no login.** No menu do botão direito, desmarque **Iniciar com o Windows** para impedir a abertura automática ou marque a opção para reativá-la.

Se mover o executável após ativar a inicialização, abra-o na nova pasta e ative a opção novamente.

## Compilar

Use o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) no Windows. Na raiz do repositório, execute:

```powershell
dotnet publish .\Battray.Tray\Battray.Tray.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o .\dist
```

O executável é gerado em `dist\BattrayDell.exe`. Para consultar os valores uma vez pelo terminal:

```powershell
dotnet run --project .\Battray.Cli\Battray.Cli.csproj
```

## Créditos e licença

Port independente baseado no [Battray de Dellabeneta Labs](https://github.com/dellabeneta/Battray). O projeto [dell-rf](https://github.com/michaelknap/dell-rf/blob/main/docs/PROTOCOL-4503.md) documenta o protocolo usado para ler a bateria.

O código está sob a [licença MIT](LICENSE) e usa a biblioteca [HidSharp](https://www.nuget.org/packages/HidSharp), sob Apache 2.0. O port não tem vínculo com a Dell Technologies.
