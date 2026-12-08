import type { SubmissionStatus, TeamRole, UserRole } from '@/types/api'

export function roleLabel(role: UserRole): string {
  return role === 'Admin' ? 'Администратор' : 'Студент'
}

export function teamRoleLabel(role: TeamRole): string {
  return role === 'Owner' ? 'Владелец' : 'Участник'
}

export function submissionStatusLabel(status: SubmissionStatus): string {
  switch (status) {
    case 'NotStarted':
      return 'Не сдано'
    case 'OnReview':
      return 'На проверке'
    case 'NeedsRevision':
      return 'На доработке'
    case 'Completed':
      return 'Выполнено'
  }
}

export type StatusTone = 'neutral' | 'info' | 'warning' | 'success'

export function statusTone(status: SubmissionStatus): StatusTone {
  switch (status) {
    case 'NotStarted':
      return 'neutral'
    case 'OnReview':
      return 'info'
    case 'NeedsRevision':
      return 'warning'
    case 'Completed':
      return 'success'
  }
}

export function paginationSummary(page: number, totalPages: number, totalCount: number): string {
  return `Страница ${page} из ${totalPages} · ${totalCount} всего`
}

export function pluralizeComments(count: number): string {
  const mod10 = count % 10
  const mod100 = count % 100
  if (mod10 === 1 && mod100 !== 11) return `${count} комментарий`
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return `${count} комментария`
  return `${count} комментариев`
}

export function pluralizeMembers(count: number): string {
  const mod10 = count % 10
  const mod100 = count % 100
  if (mod10 === 1 && mod100 !== 11) return `${count} участник`
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return `${count} участника`
  return `${count} участников`
}

export const ru = {
  brand: 'RuTeams',
  nav: {
    teams: 'Команды',
    assignments: 'Задания',
    files: 'Мои файлы',
    users: 'Пользователи',
    soon: 'скоро',
    ariaLabel: 'Основная навигация',
  },
  common: {
    save: 'Сохранить',
    cancel: 'Отмена',
    delete: 'Удалить',
    edit: 'Изменить',
    create: 'Создать',
    add: 'Добавить',
    close: 'Закрыть',
    copy: 'Скопировать',
    copied: 'Скопировано.',
    retry: 'Повторить',
    confirm: 'Подтвердить',
    loading: 'Загрузка…',
    download: 'Скачать',
    back: 'Назад',
    next: 'Вперёд',
    search: 'Поиск',
    actions: 'Действия',
    all: 'Все',
    edited: 'изменено',
    attachments: 'Вложения',
    shownOf: (shown: number, total: number) => `Показано ${shown} из ${total}`,
  },
  auth: {
    brand: 'RuTeams',
    loginTitle: 'Вход',
    registerTitle: 'Регистрация',
    email: 'Email',
    password: 'Пароль',
    displayName: 'Имя',
    passwordConfirmation: 'Подтверждение пароля',
    login: 'Войти',
    register: 'Зарегистрироваться',
    toRegister: 'Регистрация',
    toLogin: 'Войти',
    logout: 'Выйти',
    invalidCredentials: 'Неверный email или пароль.',
    serverUnavailable: 'Сервер недоступен.',
    insufficientRights: 'Недостаточно прав',
  },
  teams: {
    title: 'Команды',
    accessButton: 'Присоединиться или создать команду',
    createTab: 'Создать команду',
    joinTab: 'Присоединиться по коду',
    name: 'Название',
    inviteCode: 'Код приглашения',
    inviteCodePlaceholder: 'Например, ABCD2345',
    create: 'Создать',
    join: 'Присоединиться',
    created: 'Команда создана.',
    joined: 'Вы присоединились к команде.',
    empty: 'Пока нет команд. Создайте первую или присоединитесь по коду.',
    allTeams: 'Все команды',
    settings: 'Настройки команды',
    rename: 'Переименовать команду',
    regenerateCode: 'Обновить код',
    regenerateCodeConfirm: 'Старый код перестанет действовать. Продолжить?',
    deleteConfirm: 'Команда и все её содержимое будут удалены безвозвратно. Продолжить?',
    members: 'Участники',
    membersTitle: 'Участники команды',
    addById: 'Добавить по ID',
    addByIdHint: 'Обычно участники присоединяются по коду приглашения',
    userId: 'Идентификатор пользователя',
    remove: 'Удалить',
    removeConfirm: 'Удалить участника из команды?',
    transferOwnership: 'Передать владение',
    transferOwnershipConfirm: 'Вы передадите права владельца и станете участником.',
    newOwner: 'Новый владелец',
    newOwnerPlaceholder: 'Выберите участника',
    newOwnerRequired: 'Выберите нового владельца.',
    copyCode: 'Скопировать',
    noChannels: 'В команде пока нет каналов.',
    joinedAt: 'Дата вступления',
    userIdInvalid: 'Идентификатор должен быть в формате GUID.',
    deleteTeam: 'Удалить команду',
    inviteCodeHint: 'Поделитесь кодом, чтобы пригласить участников в команду.',
    saved: 'Изменения сохранены.',
    codeRegenerated: 'Код приглашения обновлён.',
    memberAdded: 'Участник добавлен.',
    memberRemoved: 'Участник удалён из команды.',
    ownershipTransferred: 'Владение командой передано.',
    openChannel: 'Открыть канал',
    overviewTitle: 'Обзор команды',
    overviewSubtitle: 'Каналы команды и приглашение участников.',
    deleted: 'Команда удалена.',
    settingsOwnerOnly: 'Настройки доступны только владельцу команды.',
    inviteCodeUnavailable: 'Код приглашения недоступен.',
  },
  channels: {
    title: 'Каналы',
    create: '+ Канал',
    createTitle: 'Новый канал',
    rename: 'Переименовать',
    renameTitle: 'Переименовать канал',
    manage: 'Действия с каналом',
    delete: 'Удалить',
    deleteConfirm: 'Канал и все его публикации, задания и комментарии будут удалены. Продолжить?',
    created: 'Канал создан.',
    renamed: 'Канал переименован.',
    deleted: 'Канал удалён.',
    name: 'Название канала',
    empty: 'В команде пока нет каналов.',
    postsTab: 'Публикации',
    assignmentsTab: 'Задания',
    pageComingSoon: 'Содержимое канала появится позже.',
  },
  posts: {
    new: 'Новая публикация',
    edit: 'Редактировать публикацию',
    delete: 'Удалить публикацию',
    deleteConfirm: 'Публикация и её комментарии будут удалены. Продолжить?',
    title: 'Заголовок',
    content: 'Текст',
    empty: 'Публикаций пока нет.',
    comments: 'Комментарии',
    commentsCount: 'комментариев',
    created: 'Публикация создана.',
    updated: 'Публикация обновлена.',
    deleted: 'Публикация удалена.',
    newTitle: 'Новая публикация',
    editTitle: 'Редактировать публикацию',
    openTitle: 'Открыть публикацию',
    backToChannel: 'К каналу',
    titlePlaceholder: 'О чём публикация',
    contentPlaceholder: 'Текст публикации',
    author: 'Автор',
    attachments: 'Вложения',
  },
  comments: {
    placeholder: 'Напишите комментарий',
    send: 'Отправить',
    edit: 'Редактировать',
    delete: 'Удалить',
    deleteConfirm: 'Комментарий будет удалён. Продолжить?',
    loadMore: 'Показать ещё',
    empty: 'Комментариев пока нет.',
    title: 'Комментарии',
    content: 'Комментарий',
    created: 'Комментарий добавлен.',
    updated: 'Комментарий обновлён.',
    deleted: 'Комментарий удалён.',
    save: 'Сохранить',
    cancel: 'Отмена',
    editing: 'Редактирование комментария',
  },
  assignments: {
    new: 'Новое задание',
    edit: 'Редактировать задание',
    delete: 'Удалить задание',
    deleteConfirm: 'Задание и все работы по нему будут удалены. Продолжить?',
    title: 'Название',
    description: 'Описание',
    deadline: 'Срок сдачи',
    noDeadline: 'Без срока',
    empty: 'Заданий пока нет.',
    submittedCount: 'сдали',
    discussion: 'Обсуждение',
    newTitle: 'Новое задание',
    editTitle: 'Редактировать задание',
    titlePlaceholder: 'Название задания',
    descriptionPlaceholder: 'Опишите, что нужно сделать',
    attachments: 'Вложения',
    created: 'Задание создано.',
    updated: 'Задание обновлено.',
    deleted: 'Задание удалено.',
    backToChannel: 'К каналу',
  },
  submissions: {
    myWork: 'Моя работа',
    submit: 'Сдать работу',
    resubmit: 'Отправить повторно',
    withdraw: 'Отозвать работу',
    withdrawConfirm: 'Работа вернётся в предыдущий статус. Продолжить?',
    submitTitle: 'Сдать работу',
    resubmitTitle: 'Отправить работу повторно',
    comment: 'Комментарий',
    commentPlaceholder: 'Комментарий к работе',
    attachments: 'Вложения',
    notSubmitted: 'Работа ещё не сдана.',
    workSubmitted: 'Работа отправлена на проверку.',
    withdrawn: 'Работа отозвана.',
    late: 'Просрочено',
    submittedAt: 'Отправлено',
    grade: 'Оценка',
    reviewComment: 'Комментарий проверяющего',
    tableTitle: 'Работы',
    student: 'Студент',
    submitted: 'Отправлено',
    gradeAction: 'Оценить',
    returnAction: 'Вернуть на доработку',
    filterAll: 'Все',
    filterOnReview: 'На проверке',
    filterNeedsRevision: 'На доработке',
    filterCompleted: 'Выполнено',
    filterLabel: 'Статус работы',
    gradeComment: 'Комментарий к оценке',
    gradeCommentPlaceholder: 'Что стоит улучшить',
    returnCommentPlaceholder: 'Опишите, что нужно исправить',
    empty: 'Работ пока нет.',
    gradeDialogTitle: 'Оценка работы',
    gradeField: 'Оценка',
    returnDialogTitle: 'Возврат на доработку',
    graded: 'Оценка выставлена.',
    returned: 'Работа возвращена на доработку.',
  },
  files: {
    title: 'Мои файлы',
    upload: 'Загрузить файл',
    empty: 'У вас пока нет файлов.',
    name: 'Название',
    size: 'Размер',
    uploadedAt: 'Загружен',
    status: 'Статус',
    attached: 'Прикреплён',
    notAttached: 'Не прикреплён',
    dropHint: 'Перетащите файл или нажмите для выбора',
    uploaded: 'Файл загружен.',
    removeAttachment: 'Убрать',
    uploading: 'Загрузка…',
    tooMany: 'Можно прикрепить не более 10 файлов.',
  },
  admin: {
    title: 'Пользователи',
    searchPlaceholder: 'Поиск по имени или email',
    user: 'Пользователь',
    role: 'Роль',
    registeredAt: 'Дата регистрации',
    ownRoleDisabled: 'Нельзя изменить свою роль.',
    roleUpdated: 'Роль обновлена.',
    empty: 'Пользователи не найдены.',
  },
  misc: {
    comingSoon: 'Раздел в разработке',
    assignmentsComingSoon: 'Раздел «Задания» появится позже. Пока задания доступны внутри каналов.',
    notFoundTitle: 'Страница не найдена',
    notFoundAction: 'К командам',
    notFoundText: 'Возможно, страница была удалена или адрес указан неверно.',
    pageError: 'Не удалось загрузить данные.',
    notFoundRecord: 'Запись не найдена.',
    copyFailed: 'Не удалось скопировать. Выделите код вручную.',
  },
} as const