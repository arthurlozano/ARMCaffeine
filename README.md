# ARMCaffeine

ARMCaffeine é um utilitário simples e leve para Windows que mantém o computador acordado, evitando que entre em suspensão automática.  
Ele roda discretamente na bandeja do sistema e permite configurar quando o PC deve permanecer ativo — seja na bateria, no carregador ou em ambos os casos.

📖 [Read this in English](README.en.md)

---

## ✨ Motivação

Este projeto nasceu da necessidade de impedir a suspensão automática do Windows em um **Galaxy Book Go** com processador ARM.  
Mesmo configurando as opções de energia, o Windows não respeitava corretamente as preferências, entrando em suspensão indesejada.  
O ARMCaffeine resolve isso utilizando a API moderna de **Power Requests**, garantindo que o sistema permaneça acordado de forma oficial e confiável.

---

## ⚙️ Funcionalidades

- Ícone na bandeja do sistema com menu de opções.  
- Escolha manter o PC acordado:
  - **Na bateria**  
  - **No carregador**  
  - **Ou ambos**  
- Persistência das configurações via Registro do Windows.  
- Opção para iniciar automaticamente com o Windows.  
- Ícone adaptado ao tema claro/escuro do sistema.  
- Tooltip dinâmico mostrando versão, status atual, opções ativas e se o pedido foi confirmado pela API.  
- A tela pode apagar normalmente: os pedidos são `SystemRequired` + `ExecutionRequired` (Modern Standby), sem `DisplayRequired`.  
- Log de mudanças/erros em `%LOCALAPPDATA%\ARMCaffeine\log.txt`.  
- Suporte a múltiplos idiomas.  
- Splash screen com logo ao executar manualmente (não aparece em auto‑start).

---

## 🚀 Como usar

1. Execute o **ARMCaffeine.exe**.  
2. O ícone aparecerá na bandeja do sistema.  
3. Clique com o botão direito para abrir o menu e configurar.  
4. Passe o mouse sobre o ícone para ver o status atual e opções ativas.  

---

## 🛠️ Tecnologias

- **C# / .NET Windows Forms**  
- API oficial de energia do Windows (`PowerSetRequest`, System + Execution)  
- Publish reproduzível `win-arm64` single-file framework-dependent: `dotnet publish -c Release`  
- Persistência via Registro (`HKCU\Software\ARMCaffeine`)  

---

## 📄 Licença

Este projeto é de uso pessoal e pode ser adaptado livremente.
