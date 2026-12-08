import { request } from '@/api/http'
import type { FileDto } from '@/types/file'
import type { PageQuery, PagedResult } from '@/types/paging'

export const filesApi = {
  upload: (file: File, onProgress?: (percent: number) => void) => {
    const data = new FormData()
    data.append('file', file)
    return request<FileDto>({
      url: '/api/files',
      method: 'POST',
      data,
      onUploadProgress: (event) => {
        if (!onProgress) return
        const total = event.total ?? file.size
        if (total > 0) onProgress(Math.round((event.loaded / total) * 100))
      },
    })
  },
  download: (fileId: string) =>
    request<Blob>({ url: `/api/files/${fileId}`, method: 'GET', responseType: 'blob' }),
  metadata: (fileId: string) => request<FileDto>({ url: `/api/files/${fileId}/metadata`, method: 'GET' }),
  mine: (query: PageQuery) =>
    request<PagedResult<FileDto>>({ url: '/api/files/mine', method: 'GET', params: query }),
}