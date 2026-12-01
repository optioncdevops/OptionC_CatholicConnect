import { seminaryApi, type SeminaryProfileInput } from '@prototype'

/** The seminary the person is working in. Answers from the prototype layer until the Seminary API exists. */
export const seminaryProfileService = {
  get: () => seminaryApi.current(),
  save: (input: SeminaryProfileInput) => seminaryApi.save(input),
}
