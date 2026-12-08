export const queryKeys = {
  me: () => ['auth', 'me'] as const,
  teams: (page: number) => ['teams', page] as const,
  team: (teamId: string) => ['team', teamId] as const,
  members: (teamId: string, page: number, pageSize: number) => ['members', teamId, page, pageSize] as const,
  channels: (teamId: string, page: number) => ['channels', teamId, page] as const,
  channel: (channelId: string) => ['channel', channelId] as const,
  posts: (channelId: string, page: number) => ['posts', channelId, page] as const,
  post: (postId: string) => ['post', postId] as const,
  postComments: (postId: string) => ['comments', 'post', postId] as const,
  assignmentComments: (assignmentId: string) => ['comments', 'assignment', assignmentId] as const,
  assignments: (channelId: string, page: number) => ['assignments', channelId, page] as const,
  assignment: (assignmentId: string) => ['assignment', assignmentId] as const,
  submissions: (assignmentId: string, page: number, status?: string) =>
    ['submissions', assignmentId, page, status ?? 'all'] as const,
  mySubmission: (assignmentId: string) => ['submissions', 'me', assignmentId] as const,
  myFiles: (page: number) => ['files', 'mine', page] as const,
  adminUsers: (page: number, search?: string) => ['admin', 'users', page, search ?? ''] as const,
}