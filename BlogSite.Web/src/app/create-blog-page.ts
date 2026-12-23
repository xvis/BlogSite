import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { BlogService } from './blog.service';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  selector: 'app-create-blog-page',
  styleUrl: './create-blog-page.scss',
  templateUrl: './create-blog-page.html',
})
export class CreateBlogPage {
  private readonly formBuilder = inject(FormBuilder);
  private readonly blogService = inject(BlogService);
  private readonly router = inject(Router);

  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly wordCount = signal(0);

  protected readonly createForm = this.formBuilder.nonNullable.group({
    title: ['', [Validators.required, Validators.minLength(20), Validators.maxLength(200)]],
    category: ['', [Validators.required, Validators.minLength(20), Validators.maxLength(100)]],
    article: ['', [Validators.required]],
  });

  constructor() {
    if (!sessionStorage.getItem('blogsite.accessToken')) {
      void this.router.navigateByUrl('/login');
    }
  }

  protected updateWordCount(article: string): void {
    this.wordCount.set(article.trim() ? article.trim().split(/\s+/).length : 0);
  }

  protected submit(): void {
    this.createForm.markAllAsTouched();
    this.errorMessage.set('');
    if (this.createForm.invalid || this.wordCount() < 1000 || this.isSubmitting()) {
      return;
    }

    const { title, category, article } = this.createForm.getRawValue();
    this.isSubmitting.set(true);
    this.blogService.createBlog(title, category, article).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        void this.router.navigateByUrl('/my-blogs');
      },
      error: (error: HttpErrorResponse) => {
        this.isSubmitting.set(false);
        const errors = error.error?.errors as Record<string, string[]> | undefined;
        this.errorMessage.set(errors ? Object.values(errors).flat()[0] : 'We could not publish this blog. Please try again.');
      },
    });
  }
}
