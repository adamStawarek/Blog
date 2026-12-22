import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Subject, Subscription, debounceTime, distinctUntilChanged, finalize, takeUntil } from 'rxjs';
import { Client, ImageItem } from 'src/app/core/api.generated';
import { ImageUploadService } from 'src/app/core/image-upload.service';
import { ImageLibraryResult, ImageSize } from './image-library.model';

@Component({
  selector: 'app-image-library',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatButtonToggleModule,
    MatDialogModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressBarModule
  ],
  templateUrl: './image-library.component.html',
  styleUrl: './image-library.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ImageLibraryComponent implements OnInit, OnDestroy {
  public readonly itemsPerPage = 20;
  public readonly sizes = [
    { value: ImageSize.Small, label: 'Small' },
    { value: ImageSize.Medium, label: 'Medium' },
    { value: ImageSize.Large, label: 'Large' },
    { value: ImageSize.Original, label: 'Original' }
  ];

  public images = signal<ImageItem[]>([]);
  public selectedImage = signal<ImageItem | null>(null);
  public totalItems = signal(0);
  public page = signal(0);
  public isLoading = signal(false);
  public isUploading = signal(false);

  public searchControl = new FormControl('', { nonNullable: true });
  public sizeControl = new FormControl(ImageSize.Medium, { nonNullable: true });
  public detailsForm = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    altText: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(400)] })
  });

  private _loadSubscription?: Subscription;
  private _destroy$: Subject<void> = new Subject<void>();

  constructor(
    private readonly _dialogRef: MatDialogRef<ImageLibraryComponent, ImageLibraryResult>,
    private readonly _apiClient: Client,
    private readonly _imageUploadService: ImageUploadService) { }

  ngOnInit(): void {
    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntil(this._destroy$))
      .subscribe(() => this.loadImages(0));

    this.loadImages(0);
  }

  ngOnDestroy(): void {
    this._destroy$.next();
    this._destroy$.complete();
  }

  public onPageChanged(event: PageEvent): void {
    this.loadImages(event.pageIndex);
  }

  public selectImage(image: ImageItem | null): void {
    this.selectedImage.set(image);
    this.detailsForm.reset({
      name: image?.name ?? '',
      altText: image?.altText ?? ''
    });
  }

  public uploadImages(input: HTMLInputElement): void {
    const files = Array.from(input.files ?? []);

    // Allows to choose the same file again
    input.value = '';

    if (!files.length) return;

    this.isUploading.set(true);
    this._imageUploadService.upload(files)
      .pipe(
        finalize(() => this.isUploading.set(false)),
        takeUntil(this._destroy$))
      .subscribe(urls => {
        this.searchControl.setValue('', { emitEvent: false });
        this.loadImages(0, urls[0]);
      });
  }

  public saveDetails(image: ImageItem): void {
    if (this.detailsForm.invalid) return;

    const details = this.detailsForm.getRawValue();

    this._apiClient.editImage(image.id, details)
      .pipe(takeUntil(this._destroy$))
      .subscribe(() => {
        const updatedImage = { ...image, ...details };
        this.images.update(images => images.map(x => x.id === image.id ? updatedImage : x));

        if (this.selectedImage()?.id === image.id) {
          this.selectImage(updatedImage);
        }
      });
  }

  public deleteImage(image: ImageItem): void {
    if (!confirm(`Are you sure to permanently delete '${image.name}' image?`)) {
      return;
    }

    this._apiClient.deleteImage(image.id)
      .pipe(takeUntil(this._destroy$))
      .subscribe(() => {
        const isLastOnPage = this.images().length === 1;
        this.loadImages(isLastOnPage ? Math.max(this.page() - 1, 0) : this.page());
      });
  }

  public insertImage(image: ImageItem): void {
    this._dialogRef.close({
      url: image.url,
      altText: this.detailsForm.controls.altText.value,
      size: this.sizeControl.value
    });
  }

  private loadImages(page: number, urlToSelect?: string): void {
    this._loadSubscription?.unsubscribe();

    this.isLoading.set(true);
    this._loadSubscription = this._apiClient.getImages(this.searchControl.value, page, this.itemsPerPage)
      .pipe(
        finalize(() => this.isLoading.set(false)),
        takeUntil(this._destroy$))
      .subscribe(response => {
        this.images.set(response.items);
        this.totalItems.set(response.totalItems);
        this.page.set(response.currentPage);
        this.selectImage(response.items.find(x => x.url === urlToSelect) ?? null);
      });
  }
}
