# Lembretes

App Android pessoal de **lembretes que ficam avisando de tempos em tempos** (beber água, alongar,
tomar remédio...).

Feito com **.NET MAUI Blazor Hybrid**, na mesma estrutura do GameList e do Finance: as telas são
componentes Razor rodando dentro de um app Android nativo. Não tem servidor nem acesso à internet:
os dados ficam num arquivo JSON no próprio celular e os avisos são alarmes do próprio Android.

## Funcionalidades

- **Criar lembrete** com nome e mensagem (opcional, é o texto da notificação).
- **De quanto em quanto tempo:** a cada N minutos ou N horas (atalhos: 15 min, 30 min, 1 h, 2 h, 4 h).
- **Quando fica avisando:**
  - **O dia todo** (conta a partir do horário de início), ou **só num horário** (ex.: das 08:00 às
    22:00: avisa às 08:00 e depois a cada intervalo até as 22:00). A janela pode passar da
    meia-noite (ex.: 22:00 às 02:00).
  - **Dias da semana** (atalhos: todos, Seg a Sex, fim de semana).
  - **Começa** em uma data/hora e **termina** nunca ou em uma data/hora.
- **Prévia** dos próximos avisos enquanto edita, e **Testar** para ver a notificação na hora.
- **Liga/desliga** cada lembrete na lista, sem apagar. A lista mostra o próximo aviso de cada um.
- **Botão "Parar" na notificação:** desliga o lembrete sem abrir o app (liga de novo na lista).
- Cada aviso **substitui** o anterior do mesmo lembrete (não empilha 20 notificações iguais).
- **Volta sozinho depois de reiniciar o celular** (e depois de atualizar o app ou mudar a hora).
- **Backup:** exporta tudo para um `.json` (pelo "Compartilhar" do Android) e importa de volta.

## Como funciona o agendamento

Cada lembrete tem só **um** alarme agendado no Android: o próximo aviso. Quando ele dispara, o app
mostra a notificação e agenda o seguinte. Se o celular ficou desligado e perdeu avisos, eles não
chegam todos de uma vez: o app só pula para o próximo horário.

O cálculo fica em `Models/Agenda.cs` (C# puro, sem Android), então dá pra testar à parte.

## Permissões (Samsung)

Na tela **⚙ Configurações** o app mostra o estado de cada uma:

| Permissão | Pra quê | Como liberar |
|---|---|---|
| Notificações | Sem ela nada aparece | O app pergunta ao salvar o primeiro lembrete |
| Bateria sem restrições | A Samsung atrasa ou corta avisos de apps "otimizados" | Botão **Ajustar** (ou Config. do Android → Apps → Lembretes → Bateria → **Sem restrições**) |
| Alarmes exatos | Avisar no minuto certo | Já vem liberado no Android 13+ |

Mesmo assim, com intervalos muito curtos (menos de ~10 min) e o celular parado na mesa por muito
tempo, o Android pode juntar ou atrasar um pouco os avisos para economizar bateria.

**"Forçar parada"** nas configurações do Android apaga os alarmes: abra o app uma vez que ele
reagenda tudo.

## Estrutura

```
MeusLembretes.Core/        Razor Class Library: telas, modelo e armazenamento
  Models/Lembrete.cs             O lembrete (intervalo, janela de horário, dias, início/fim)
  Models/Agenda.cs               Cálculo do próximo aviso e textos ("A cada 30 min · Seg a Sex")
  Data/LembreteStore.cs          Leitura/gravação do lembretes.json, exportar/importar
  Services/Platform.cs           Interfaces INotificador (alarmes) e IFileExchange (arquivos)
  Components/Pages/              Home (lista), Editar (novo/editar), Config (permissões e backup)
  Components/Ui/                 DateInput
  wwwroot/app.css                Tema escuro, layout mobile
MeusLembretes.Mobile/      App MAUI (Android): hospeda as telas num BlazorWebView
  MauiProgram.cs                 Registro dos serviços; reagenda os alarmes ao abrir
  Services/                      Compartilhar/escolher arquivo
  Platforms/Android/
    Alarmes.cs                   AlarmManager + notificação (canal, botão "Parar")
    LembreteReceiver.cs          Recebe o alarme: mostra a notificação e agenda o próximo
    BootReceiver.cs              Reagenda tudo ao ligar o celular / atualizar o app
    AndroidNotificador.cs        INotificador para as telas (permissões, testar)
    Resources/drawable/          Ícone da barra de notificações
```

## Requisitos

- **Visual Studio 2026** (Community serve) com o workload
  **Desenvolvimento de interface do usuário de aplicativo multiplataforma do .NET**
  (*.NET Multi-platform App UI development*). Ele traz o .NET 10, o MAUI e o Android SDK.
- Ou, só pela linha de comando: .NET 10 SDK + `dotnet workload install maui-android`.
- Celular Android 7.0 ou superior.

## Rodar no celular

1. No celular, ative **Opções do desenvolvedor → Depuração USB** e conecte no cabo.
2. Abra `MeusLembretes.sln`, escolha o celular como destino e aperte **F5**.

Pela linha de comando:

```
cd MeusLembretes.Mobile
dotnet build -t:Run -f net10.0-android
```

## Gerar o APK

```
cd MeusLembretes.Mobile
dotnet publish -f net10.0-android -c Release
```

O APK fica em `bin/Release/net10.0-android/publish/com.joao.lembretes-Signed.apk`. Copie para o
celular e instale. Sem keystore configurado, ele é assinado com a chave de debug, o que basta para
uso pessoal.

Para atualizar, instale o APK novo por cima: os dados continuam. **Desinstalar apaga os dados**,
então exporte um backup antes.
