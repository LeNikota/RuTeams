import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { filesApi } from '@/api/endpoints/files'
import { queryKeys } from '@/api/queryKeys'
import { saveBlob } from '@/lib/saveBlob'

export function useMyFilesQuery(page: number, pageSize = 20) {
  return useQuery({
    queryKey: queryKeys.myFiles(page),
    queryFn: () => filesApi.mine({ page, pageSize }),
  })
}

export function useUploadFile() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (file: File) => filesApi.upload(file),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['files', 'mine'] })
    },
  })
}

export function useDownloadFile() {
  return useMutation({
    mutationFn: ({ id, name }: { id: string; name: string }) =>
      filesApi.download(id).then((blob) => saveBlob(blob, name)),
  })
}