# Recuperação do ditado global do ChatGPT

O programa DitadoGlobal.exe roda na sessão do usuário e inicia pelo atalho **Recuperar ditado global** na pasta Inicializar do Windows. A instalação fica em `%LOCALAPPDATA%\Programs\DitadoGlobal`. O código não modifica a instalação do ChatGPT, não captura o teclado ou áudio, não lê transcrições e não acessa a rede.

## Comportamento

- Confere o registro `%TEMP%\codex-global-dictation-window.lock\owner.json` ao iniciar. Observa a criação e remoção da pasta e o encerramento do processo que consta no registro. Faz também uma conferência de contingência a cada minuto.
- Preserva o registro de um processo que pode ter criado o arquivo. Se o PID sumiu ou o processo começou depois da gravação, confere novamente o conteúdo e as datas antes de renomear a pasta. Para serviços com horário inacessível, considera a idade do registro em relação ao tempo ligado do Windows, com margem de dois minutos.
- Ignora formatos desconhecidos, pastas com outros arquivos e redirecionamentos. Mantém a cópia antiga na mesma pasta temporária com sufixo .old. O Windows pode limpar arquivos temporários.
- O histórico local em `atividade.log` indica início e recuperações. O componente não fecha o ChatGPT, não muda a opção de ditado e não interfere no Bitdefender.
- Se o ChatGPT tentar ativar o recurso antes da recuperação, pode ser necessário desligar e ligar o ditado global no aplicativo. A solução depende do formato atual do registro.

## Controle

Para desativar sem tocar no ChatGPT, execute `.\Desativar.ps1` nesta pasta. O script retira o atalho e encerra somente o executável instalado neste diretório de programas. Para reativar execute `.\Instalar.ps1`.

Para compilar o código-fonte e rodar os testes isolados, execute `.\Compilar.ps1` no PowerShell com o .NET Framework 4.x do Windows. O instalador recusa substituir um binário diferente. Os testes usam apenas uma pasta temporária própria e processos de teste.
