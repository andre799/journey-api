# Documentação de Requisitos — Plataforma de Jornada

## Visão Geral
Sistema de registro e gestão de jornada de trabalho desenvolvido para a empresa Dungeons & Dragons Group[cite: 1]. A plataforma visa solucionar as inconsistências de horário geradas por processos manuais[cite: 1], suportando equipes distribuídas internacionalmente (Brasil e Europa)[cite: 1]. A solução garante a integridade dos fusos horários, o controle de acessos e a categorização das atividades (presencial, remoto e viagens).

---

## Módulo 1: Autenticação e Controle de Acesso
Garante a segurança da aplicação e o direcionamento correto das funcionalidades de acordo com a responsabilidade do usuário.

*   **Login de Usuários:** Autenticação de acesso utilizando e-mail e senha.
*   **Segurança (JWT):** Geração, validação e expiração de tokens para comunicação segura entre Frontend e Backend.
*   **Perfis de Acesso (RBAC):**
    *   **Colaborador:** Perfil padrão. Acesso restrito para registrar o próprio ponto e visualizar o próprio histórico.
    *   **Gestor:** Perfil administrativo. Acesso global para gerenciar colaboradores e acompanhar a rotina de todo o time[cite: 1].

---

## Módulo 2: Gestão de Usuários
Módulo administrativo restrito aos usuários com perfil de Gestor para provisionamento da equipe.

*   **Listagem de Equipe:** Visualização de todos os colaboradores cadastrados na base.
*   **Cadastro de Colaborador:** Formulário para inclusão de novos usuários na plataforma, contendo:
    *   Nome e E-mail.
    *   Senha (armazenada via Hash seguro).
    *   Perfil de Acesso.
    *   Localidade Base (escritório principal de alocação do usuário).
*   *Nota Técnica:* O sistema não possui auto-cadastro aberto. Um usuário Gestor administrador ("Seed") é injetado no banco de dados na primeira execução da API para permitir a configuração inicial do ambiente.

---

## Módulo 3: Parametrização de Localidades
Estrutura para suportar o trânsito internacional e as diferentes sedes da empresa.

*   **Base de Localidades:** Cadastro interno (via banco de dados) mapeando as filiais e bases da empresa (ex: Brasil, França, Espanha).
*   **Categorização de Contexto:** Definição do modelo de trabalho no momento do registro da jornada (Home Office, Presencial ou Viagem).

---

## Módulo 4: Registro de Jornada
O núcleo do sistema, focado em auditoria, imutabilidade e facilidade de uso diário.

*   **Apontamento em Tempo Real:** Registros baseados na hora exata do servidor no momento do clique, impedindo adulterações manuais de horário.
*   **Início de Jornada:** Ao iniciar o expediente, o colaborador informa o seu status atual:
    *   **Seleção de Contexto:** Define se está em *Home Office*, *Presencial* ou *Viagem*.
    *   **Seleção de Localidade:** Se presencial ou em viagem, seleciona de qual base/país está operando. Se em Home Office, o sistema assume automaticamente a Localidade Base do seu cadastro.
*   **Fim de Jornada:** O colaborador encerra a atividade em andamento, atualizando o registro aberto com o horário de término.
*   **Gestão de Fusos Horários:** Todas as transações são persistidas no banco de dados exclusivamente no formato UTC e convertidas para o horário local dinamicamente pela interface web.

---

## Módulo 5: Consultas e Relatórios
Módulo focado em dar visibilidade sobre as informações registradas[cite: 1].

*   **Histórico Individual:** Tela para o colaborador visualizar seus próprios registros passados.
*   **Painel do Gestor:** Tela consolidada para a liderança e RH acompanharem os apontamentos de toda a equipe, resolvendo a dificuldade de acompanhamento da rotina mencionada no escopo original[cite: 1].

---

## Stack Tecnológica
*   **Backend:** .NET 8 (C#) com ASP.NET Core Web API.
*   **Frontend:** Angular (Standalone Components).
*   **Persistência:** SQLite com Entity Framework Core (Code-First).

---

## Backlog / Melhorias Futuras (Fora do MVP)
*   Implementação de apontamento de pausas/intervalos durante a jornada.
*   Funcionalidade de edição e aprovação de registros retroativos pelo Gestor, gerando uma trilha de auditoria e justificativas.