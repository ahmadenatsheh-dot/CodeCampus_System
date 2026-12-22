FROM python:3.13-slim
WORKDIR /srv
RUN pip install --no-cache-dir 'flask>=3.1,<4' 'redis>=6,<8' 'boto3>=1.40,<2' 'gunicorn>=23,<27'
COPY gateway.py .
USER 10001
CMD ["gunicorn","--bind","127.0.0.1:8012","--threads","6","--workers","2","gateway:app"]
