# Journey API

API para registro e gestão de jornada de trabalho, criada para suportar equipes distribuídas internacionalmente com controle de acesso, integridade de horários em UTC e categorização do contexto da jornada.

## Status do Projeto

O backend já cobre o escopo do MVP descrito em `ProjectOverview.md`.

Isso significa que já é possível iniciar o desenvolvimento do front-end com segurança, pois a API já oferece:

- autenticação com JWT
- controle de acesso por perfil
- gestão de usuários
- gestão de localidades
- registro de início e fim de jornada
- histórico individual
- visão consolidada para gestor

As pendências restantes estão alinhadas ao backlog futuro do próprio overview e não bloqueiam o front.

## Stack Tecnológica

- .NET 10
- ASP.NET Core Minimal API
- Entity Framework Core
- SQLite
- JWT Bearer Authentication
- Swagger / OpenAPI

## Funcionalidades Implementadas

### 1. Autenticação e Controle de Acesso

- Login com e-mail e senha
- Geração de token JWT com expiração configurável
- Controle de acesso baseado em roles
- Perfis disponíveis:
  - `Collaborator`: acesso aos próprios dados e jornadas
  - `Manager`: acesso administrativo e visão global da equipe

### 2. Gestão de Usuários

Funcionalidades disponíveis para gestores:

- listar usuários
- consultar usuário por id
- cadastrar colaborador ou gestor
- excluir usuário
- impedir autoexclusão do gestor autenticado
- validação de localidade base ativa no cadastro
- armazenamento seguro de senha com hash

Além disso, existe:

- endpoint para o usuário autenticado consultar o próprio perfil
- seed automático de um usuário gestor inicial na primeira execução

### 3. Gestão de Localidades

Funcionalidades implementadas:

- listar localidades ativas para usuários autenticados
- listar todas as localidades para gestores
- consultar localidade por id
- cadastrar localidade
- editar localidade
- excluir localidade
- validar fuso horário informado
- impedir duplicidade por nome + código do país
- impedir exclusão quando houver vínculos com usuários ou jornadas

Seeds iniciais configurados:

- Brasil
- Espanha
- Itália

Também é criada automaticamente a localidade padrão usada para o seed do administrador, caso ela ainda não exista.

### 4. Registro de Jornada

Funcionalidades implementadas:

- consultar jornada aberta do usuário autenticado
- iniciar jornada
- encerrar jornada
- listar histórico do próprio usuário
- listar histórico consolidado da equipe para gestores

Regras implementadas:

- os horários são gerados exclusivamente pelo servidor
- os registros são persistidos em UTC
- o usuário não pode abrir mais de uma jornada ao mesmo tempo
- `HomeOffice` usa automaticamente a localidade base do usuário
- `OnSite` e `Travel` exigem seleção de localidade ativa
- o encerramento só pode ocorrer se existir uma jornada aberta

### 5. Integridade de Dados

Além das validações da API, o banco possui regras para proteger o domínio:

- constraint para impedir `EndedAtUtc` menor que `StartedAtUtc`
- índice único parcial para garantir apenas uma jornada aberta por usuário
- relacionamentos com restrição de exclusão em dados vinculados

## Estrutura Funcional da API

### Usuários

- `POST /users/login` - autenticação
- `GET /users/me` - dados do usuário autenticado
- `GET /users` - listagem da equipe (`ManagerOnly`)
- `GET /users/{id}` - detalhe de usuário (`ManagerOnly`)
- `POST /users` - cadastro de usuário (`ManagerOnly`)
- `DELETE /users/{id}` - exclusão de usuário (`ManagerOnly`)

### Localidades

- `GET /locations/active` - localidades ativas para uso operacional
- `GET /locations` - listagem completa (`ManagerOnly`)
- `GET /locations/{id}` - detalhe (`ManagerOnly`)
- `POST /locations` - cadastro (`ManagerOnly`)
- `PUT /locations/{id}` - edição (`ManagerOnly`)
- `DELETE /locations/{id}` - exclusão (`ManagerOnly`)

### Jornadas

- `GET /journeys/open` - jornada aberta do usuário autenticado
- `POST /journeys/start` - iniciar jornada
- `POST /journeys/end` - encerrar jornada
- `GET /journeys/me` - histórico individual
- `GET /journeys/team` - visão consolidada da equipe (`ManagerOnly`)

## Modelos de Negócio Principais

### User

Representa colaboradores e gestores.

Campos principais:

- `Id`
- `Name`
- `Email`
- `PasswordHash`
- `Role`
- `BaseLocationId`
- `IsActive`
- `CreatedAtUtc`

### Location

Representa bases, sedes ou países de operação.

Campos principais:

- `Id`
- `Name`
- `Country`
- `CountryCode`
- `TimeZoneId`
- `IsActive`

### JourneyRecord

Representa um registro de jornada.

Campos principais:

- `Id`
- `UserId`
- `WorkContext`
- `LocationId`
- `StartedAtUtc`
- `EndedAtUtc`
- `CreatedAtUtc`

### WorkContext

Contextos disponíveis:

- `HomeOffice`
- `OnSite`
- `Travel`

## Decisões de Negócio Assumidas

Interpretei que, devido às viagens e à operação internacional mencionadas no briefing, o simples registro de entrada e saída não seria suficiente. Por isso, a API foi construída considerando o contexto da jornada, para que o gestor consiga saber se o tempo registrado ocorreu em home office, presencialmente ou em viagem.

Também interpretei que a localidade não é apenas um cadastro auxiliar, mas parte da regra de negócio da jornada. Por isso, quando o colaborador registra `HomeOffice`, o sistema assume automaticamente a localidade base do seu cadastro. Já nos contextos `OnSite` e `Travel`, a escolha de uma localidade ativa passa a ser obrigatória.

Considerei ainda que o requisito de integridade de fusos horários exigia centralização total do horário no backend. Por isso, a API não aceita horário manual para abertura ou encerramento de jornada. Todos os horários são gerados no servidor e armazenados em UTC, deixando a conversão para horário local sob responsabilidade da interface.

Por fim, interpretei que o acompanhamento citado no briefing exigia dois níveis claros de visibilidade: o colaborador precisa enxergar apenas seus próprios apontamentos, enquanto o gestor precisa de visão ampliada sobre o time. Isso guiou a separação de responsabilidades nos endpoints e nas permissões.

## Decisão Técnica: Controle de Acesso e Perfis (RBAC)

Baseado no contexto de que a comunicação ocorre entre colaboradores, gestores e acompanhamento administrativo da equipe, foi implementado um controle de acesso baseado em roles utilizando claims no JWT.

O sistema possui os perfis:

- `Collaborator`: acesso restrito aos próprios dados e à própria jornada
- `Manager`: visão macro da equipe e acesso administrativo

Essa separação garante segurança da informação, reduz exposição indevida de dados operacionais e atende à necessidade de acompanhamento da rotina descrita no escopo.

## Seed Inicial do Sistema

Na primeira execução da API:

- as migrations são aplicadas automaticamente
- as localidades iniciais são garantidas
- um usuário gestor inicial é criado automaticamente, se ainda não existir

Configuração padrão em `appsettings.json`:

- e-mail: `admin@journey.local`
- senha: `Admin@123456`

Esses valores podem ser alterados pela seção `InitialAdmin`.

## Como Executar o Projeto

### Pré-requisitos

- .NET 10 SDK

### Passos

1. Restaurar dependências
2. Executar a API

Exemplo:

- `dotnet restore`
- `dotnet run`

A aplicação utiliza por padrão:

- `http://localhost:5283`
- `https://localhost:7249`

## Configurações Relevantes

### Banco de dados

Arquivo SQLite padrão:

- `journey.sqlite`

### JWT

Seção configurável em `appsettings.json`:

- `Issuer`
- `Audience`
- `SecretKey`
- `ExpirationInMinutes`

### Administrador inicial

Seção configurável em `appsettings.json`:

- `Name`
- `Email`
- `Password`
- `DefaultLocationName`
- `DefaultCountry`
- `DefaultCountryCode`
- `DefaultTimeZoneId`

## Considerações para o Front-end

O front já pode ser iniciado com as seguintes frentes:

- tela de login
- área do colaborador
  - meu perfil
  - minha jornada atual
  - iniciar jornada
  - encerrar jornada
  - histórico individual
- área do gestor
  - gestão de usuários
  - gestão de localidades
  - painel consolidado de jornadas

Também já é possível implementar a conversão de UTC para horário local na interface com base no `TimeZoneId` da localidade.

## Melhorias Futuras

Foram pensadas algumas evoluções futuras para o produto, sem impactar o MVP já entregue:

- solicitação de edição de jornada com aprovação do gestor
- trilha de auditoria para alterações retroativas
- apontamento de pausas e intervalos
- exportação de relatórios em XLS e PDF
- dashboards gerenciais com indicadores e filtros avançados
- relatórios por período, localidade, usuário e contexto de trabalho
- visão específica para RH
- paginação e filtros nas consultas consolidadas

## Conclusão

O backend está pronto para suportar o início do desenvolvimento do front-end dentro do escopo previsto no overview. O MVP de autenticação, administração básica, parametrização de localidades, registro de jornada e consultas principais já está implementado.