import { useQuery } from '@tanstack/react-query'
import { resourceService } from '../services/resourceService'

/** Query keys of the Resources module. */
export const resourceKeys = {
  all: ['resources'] as const,
}

/** The Catholic links and the resources of the parish. */
export const useResources = () => useQuery({ queryKey: resourceKeys.all, queryFn: () => resourceService.getResources(), select: (result) => result.data })

/** The file of a resource, read when its window opens (`id` undefined keeps the query off). */
export const useResourceFile = (id: number | undefined) => useQuery({ queryKey: [...resourceKeys.all, 'file', id], queryFn: () => resourceService.getResourceFile(id ?? 0), enabled: id !== undefined })
