export enum ImageSize {
  Small = 'sm',
  Medium = 'md',
  Large = 'lg',
  Original = 'original'
}

export interface ImageLibraryResult {
  url: string;
  altText: string;
  size: ImageSize;
}
