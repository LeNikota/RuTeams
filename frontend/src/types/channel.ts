export interface ChannelDto {
  id: string
  teamId: string
  name: string
  createdAtUtc: string
}

export interface CreateChannelRequest {
  name: string
}

export interface UpdateChannelRequest {
  name: string
}